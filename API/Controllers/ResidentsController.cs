using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using API.Data;
using API.DTOs;
using API.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace API.Controllers;

/// <summary>
/// Финансовые карточки жильцов, расчет текущего баланса и список должников (через VIEW v_resident_balances).
/// Персональные данные (ФИО, группа, комната, телефон) подтягиваются клиентским приложением из внешнего API по id_user.
/// </summary>
[ApiController]
[Authorize]
[Route("api/[controller]")]
[Produces("application/json")]
public class ResidentsController : ControllerBase
{
    private readonly DormitoryPaymentsContext _db;

    public ResidentsController(DormitoryPaymentsContext db) => _db = db;

    /// <summary>Получить список всех карточек жильцов с их текущими тарифами.</summary>
    /// <response code="200">Список карточек жильцов успешно получен.</response>
    [HttpGet]
    [Authorize(Roles = "admin,accountant")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll()
    {
        var list = await _db.Residents
            .Include(r => r.Tariff)
            .Select(r => new
            {
                r.Id,
                r.TariffId,
                TariffName = r.Tariff.CategoryName,
                TariffTotal = r.Tariff.RentAmount + r.Tariff.UtilitiesAmount,
                r.BenefitDoc,
                r.SyncedAt,
                r.CreatedAt
            })
            .ToListAsync();
        return Ok(list);
    }

    /// <summary>Получить финансовую карточку жильца по внутреннему ID.</summary>
    /// <param name="id">Внутренний ID жильца из таблицы residents.</param>
    /// <response code="200">Карточка жильца найдена.</response>
    /// <response code="404">Жилец не найден.</response>
    [HttpGet("{id:int}")]
    [Authorize(Roles = "admin,accountant,student")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(uint id)
    {
        if (IsForbiddenForStudent(id)) return Forbid();
        var item = await _db.Residents
            .Include(r => r.Tariff)
            .Where(r => r.Id == id)
            .Select(r => new
            {
                r.Id,
                r.TariffId,
                TariffName = r.Tariff.CategoryName,
                TariffTotal = r.Tariff.RentAmount + r.Tariff.UtilitiesAmount,
                r.BenefitDoc,
                r.SyncedAt,
                r.CreatedAt
            })
            .FirstOrDefaultAsync();
        return item is null ? NotFound($"Жилец с ID {id} не найден.") : Ok(item);
    }

    /// <summary>Получить актуальное сальдо (долг/переплату) жильца из представления v_resident_balances.</summary>
    /// <remarks>
    /// Считает автоматически: totalCharged (сумма всех начислений) − totalPaidVerified (сумма только подтвержденных чеков).
    /// Положительный balance означает долг, 0 — оплачено полностью, отрицательный — переплата.
    /// </remarks>
    /// <param name="id">ID жильца.</param>
    /// <response code="200">Актуальный баланс жильца возвращен.</response>
    /// <response code="404">Жилец не найден.</response>
    [HttpGet("{id:int}/balance")]
    [Authorize(Roles = "admin,accountant,student")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetBalance(uint id)
    {
        if (IsForbiddenForStudent(id)) return Forbid();
        var balance = await _db.VResidentBalances
            .FirstOrDefaultAsync(b => b.ResidentId == id);
        return balance is null ? NotFound($"Баланс для жильца ID {id} не найден.") : Ok(balance);
    }

    /// <summary>Получить список всех должников (жильцы с balance &gt; 0), отсортированный по убыванию долга.</summary>
    /// <remarks>Используется бухгалтером для контроля задолженностей и формирования отчетов.</remarks>
    /// <response code="200">Список должников успешно получен.</response>
    [HttpGet("debtors")]
    [Authorize(Roles = "admin,accountant")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetDebtors()
    {
        var debtors = await _db.VResidentBalances
            .Where(b => b.Balance > 0)
            .OrderByDescending(b => b.Balance)
            .ToListAsync();
        return Ok(debtors);
    }

    /// <summary>Создать финансовую карточку жильца (назначить тариф и льготный документ).</summary>
    /// <response code="201">Карточка жильца создана.</response>
    [HttpPost]
    [Authorize(Roles = "admin,accountant")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(ResidentCreateUpdateDto dto)
    {
        var entity = new Resident
        {
            TariffId = dto.TariffId,
            BenefitDoc = dto.BenefitDoc,
            SyncedAt = dto.SyncedAt ?? DateTime.Now
        };
        _db.Residents.Add(entity);
        await _db.SaveChangesAsync();
        return CreatedAtAction(nameof(GetById), new { id = entity.Id }, entity);
    }

    /// <summary>Изменить текущий тариф или документ-основание льготы жильца.</summary>
    /// <param name="id">ID жильца.</param>
    /// <param name="dto">Новый тариф и реквизиты справки.</param>
    /// <response code="204">Карточка обновлена.</response>
    /// <response code="404">Жилец не найден.</response>
    [HttpPut("{id:int}")]
    [Authorize(Roles = "admin,accountant")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(uint id, ResidentCreateUpdateDto dto)
    {
        var entity = await _db.Residents.FindAsync(id);
        if (entity is null) return NotFound($"Жилец с ID {id} не найден.");

        entity.TariffId = dto.TariffId;
        entity.BenefitDoc = dto.BenefitDoc;
        entity.SyncedAt = dto.SyncedAt ?? DateTime.Now;

        await _db.SaveChangesAsync();
        return NoContent();
    }

    /// <summary>Удалить карточку жильца (возможно только при отсутствии начислений и платежей).</summary>
    /// <param name="id">ID удаляемого жильца.</param>
    /// <response code="204">Карточка удалена.</response>
    /// <response code="404">Жилец не найден.</response>
    /// <response code="409">Удаление запрещено: у жильца есть история начислений или оплат.</response>
    [HttpDelete("{id:int}")]
    [Authorize(Roles = "admin,accountant")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(uint id)
    {
        var entity = await _db.Residents.FindAsync(id);
        if (entity is null) return NotFound($"Жилец с ID {id} не найден.");
        _db.Residents.Remove(entity);
        try
        {
            await _db.SaveChangesAsync();
            return NoContent();
        }
        catch (DbUpdateException)
        {
            return Conflict("Нельзя удалить жильца: есть связанные начисления или платежи.");
        }
    }

    private bool IsForbiddenForStudent(uint targetResidentId)
    {
        if (!User.IsInRole("student")) return false;
        var claimVal = User.FindFirstValue("resident_id");
        return !uint.TryParse(claimVal, out var myResidentId) || myResidentId != targetResidentId;
    }
}
