using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using API.Data;
using API.DTOs;
using API.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace API.Controllers;

/// <summary>
/// Выставление и просмотр начислений за проживание.
/// Поддерживает дробное выставление 2+ счетов в один месяц с разными тарифами (например, полмесяца по льготе и полмесяца без).
/// </summary>
[ApiController]
[Authorize]
[Route("api/[controller]")]
[Produces("application/json")]
public class ChargesController : ControllerBase
{
    private readonly DormitoryPaymentsContext _db;

    public ChargesController(DormitoryPaymentsContext db) => _db = db;

    /// <summary>Получить все начисления по общежитию (с вычисляемой итоговой суммой totalAmount).</summary>
    /// <response code="200">Список начислений отсортирован от новых к старым.</response>
    [HttpGet]
    [Authorize(Roles = "admin,accountant")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll()
    {
        var list = await _db.Charges
            .OrderByDescending(c => c.PeriodStart)
            .Select(c => new
            {
                c.Id,
                c.ResidentId,
                c.TariffId,
                c.PeriodStart,
                c.PeriodEnd,
                c.DaysCount,
                c.RentAmount,
                c.UtilitiesAmount,
                TotalAmount = c.RentAmount + c.UtilitiesAmount,
                c.DueDate,
                c.CreatedByUserId,
                c.CreatedAt
            })
            .ToListAsync();
        return Ok(list);
    }

    /// <summary>Получить историю всех начислений конкретного жильца.</summary>
    /// <param name="residentId">ID жильца из таблицы residents.</param>
    /// <response code="200">Список начислений жильца возвращен.</response>
    [HttpGet("resident/{residentId:int}")]
    [Authorize(Roles = "admin,accountant,student")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetByResident(uint residentId)
    {
        if (IsForbiddenForStudent(residentId)) return Forbid();
        var list = await _db.Charges
            .Where(c => c.ResidentId == residentId)
            .OrderByDescending(c => c.PeriodStart)
            .Select(c => new
            {
                c.Id,
                c.ResidentId,
                c.TariffId,
                c.PeriodStart,
                c.PeriodEnd, 
                c.DaysCount,
                c.RentAmount,
                c.UtilitiesAmount,
                TotalAmount = c.RentAmount + c.UtilitiesAmount,
                c.DueDate,
                c.CreatedByUserId,
                c.CreatedAt
            })
            .ToListAsync();
        return Ok(list);
    }

    /// <summary>Выставить счет за произвольный период с автоматическим расчетом суммы по тарифу и дням.</summary>
    /// <remarks>
    /// Бизнес-логика:
    /// 1. Проверяется, что даты нового счета не пересекаются с уже выставленными счетами этого жильца.
    /// 2. Позволяет выставить 2 счета за один месяц (например, 2026-11-01..2026-11-15 по льготе и 2026-11-16..2026-11-30 без льготы).
    /// 3. Для помесячных тарифов сумма пересчитывается пропорционально: тариф × (кол-во дней / дней в месяце).
    /// 4. Для посуточных тарифов (заочники): тариф × кол-во дней.
    ///
    /// Пример запроса (первая половина ноября по льготе СВО — tariffId = 6):
    ///
    ///     POST /api/charges
    ///     {
    ///       "residentId": 1,
    ///       "tariffId": 6,
    ///       "periodStart": "2026-11-01",
    ///       "periodEnd": "2026-11-15",
    ///       "dueDate": "2026-11-25",
    ///       "createdByUserId": "empl_4"
    ///     }
    /// </remarks>
    /// <response code="201">Счет успешно сформирован и сохранен в БД.</response>
    /// <response code="400">Дата окончания меньше даты начала.</response>
    /// <response code="404">Указанный тариф не найден.</response>
    /// <response code="409">На пересекающиеся даты этому жильцу уже выставлен счет.</response>
    [HttpPost]
    [Authorize(Roles = "admin,accountant")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(ChargeCreateDto dto)
    {
        if (dto.PeriodEnd < dto.PeriodStart)
            return BadRequest("Дата окончания периода меньше даты начала.");

        bool hasOverlap = await _db.Charges.AnyAsync(c =>
            c.ResidentId == dto.ResidentId &&
            c.PeriodStart <= dto.PeriodEnd &&
            c.PeriodEnd >= dto.PeriodStart);

        if (hasOverlap)
            return Conflict("На пересекающиеся даты этому жильцу уже выставлен счет.");

        var tariff = await _db.Tariffs.FindAsync(dto.TariffId);
        if (tariff is null)
            return NotFound($"Тариф с ID {dto.TariffId} не найден.");

        int days = dto.PeriodEnd.DayNumber - dto.PeriodStart.DayNumber + 1;
        decimal rent, utilities;

        if (tariff.BillingUnit == "day")
        {
            rent = Math.Round(tariff.RentAmount * days, 2, MidpointRounding.AwayFromZero);
            utilities = Math.Round(tariff.UtilitiesAmount * days, 2, MidpointRounding.AwayFromZero);
        }
        else
        {
            int daysInMonth = DateTime.DaysInMonth(dto.PeriodStart.Year, dto.PeriodStart.Month);
            decimal ratio = (decimal)days / daysInMonth;
            rent = Math.Round(tariff.RentAmount * ratio, 2, MidpointRounding.AwayFromZero);
            utilities = Math.Round(tariff.UtilitiesAmount * ratio, 2, MidpointRounding.AwayFromZero);
        }

        var charge = new Charge
        {
            ResidentId = dto.ResidentId,
            TariffId = dto.TariffId,
            PeriodStart = dto.PeriodStart,
            PeriodEnd = dto.PeriodEnd,
            DaysCount = (ushort)days,
            RentAmount = rent,
            UtilitiesAmount = utilities,
            DueDate = dto.DueDate,
            CreatedByUserId = dto.CreatedByUserId
        };

        _db.Charges.Add(charge);
        await _db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetByResident), new { residentId = charge.ResidentId }, new
        {
            charge.Id,
            charge.ResidentId,
            charge.TariffId,
            charge.PeriodStart,
            charge.PeriodEnd,
            charge.DaysCount,
            charge.RentAmount,
            charge.UtilitiesAmount,
            TotalAmount = charge.RentAmount + charge.UtilitiesAmount,
            charge.DueDate
        });
    }

    /// <summary>Удалить ошибочно выставленное начисление (привязанные платежи останутся с charge_id = null).</summary>
    /// <param name="id">ID удаляемого начисления.</param>
    /// <response code="204">Начисление удалено.</response>
    /// <response code="404">Начисление не найдено.</response>
    [HttpDelete("{id:long}")]
    [Authorize(Roles = "admin,accountant")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(ulong id)
    {
        var entity = await _db.Charges.FindAsync(id);
        if (entity is null) return NotFound($"Начисление с ID {id} не найдено.");
        _db.Charges.Remove(entity);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    private bool IsForbiddenForStudent(uint targetResidentId)
    {
        if (!User.IsInRole("student")) return false;
        var claimVal = User.FindFirstValue("resident_id");
        return !uint.TryParse(claimVal, out var myResidentId) || myResidentId != targetResidentId;
    }
}
