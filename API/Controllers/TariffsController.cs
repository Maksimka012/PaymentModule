using Microsoft.AspNetCore.Authorization;
using API.Data;
using API.DTOs;
using API.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace API.Controllers;

/// <summary>
/// Управление справочником тарифов и льготных категорий проживания (13 базовых тарифов техникума).
/// </summary>
[ApiController]
[Authorize]
[Route("api/[controller]")]
[Produces("application/json")]
public class TariffsController : ControllerBase
{
    private readonly DormitoryPaymentsContext _db;

    public TariffsController(DormitoryPaymentsContext db) => _db = db;

    /// <summary>Получить все тарифы с автоматическим расчетом итоговой суммы и признака бесплатности.</summary>
    /// <remarks>
    /// В БД поля totalAmount и isFree не хранятся (нормализация), поэтому API вычисляет их динамически:
    /// totalAmount = rentAmount + utilitiesAmount, isFree = (totalAmount == 0).
    /// </remarks>
    /// <response code="200">Список всех тарифов успешно возвращен.</response>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll()
    {
        var list = await _db.Tariffs
            .Select(t => new
            {
                t.Id,
                t.ResidentType,
                t.CategoryName,
                t.BillingUnit,
                t.RentAmount,
                t.UtilitiesAmount,
                TotalAmount = t.RentAmount + t.UtilitiesAmount,
                IsFree = (t.RentAmount + t.UtilitiesAmount) == 0,
                t.ValidFrom,
                t.ValidTo,
                t.Note
            })
            .ToListAsync();
        return Ok(list);
    }

    /// <summary>Получить конкретный тариф по его ID.</summary>
    /// <param name="id">Идентификатор тарифа (1..13).</param>
    /// <response code="200">Тариф найден.</response>
    /// <response code="404">Тариф с указанным ID не найден.</response>
    [HttpGet("{id:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(uint id)
    {
        var t = await _db.Tariffs.FindAsync(id);
        if (t is null) return NotFound($"Тариф с ID {id} не найден.");
        return Ok(new
        {
            t.Id,
            t.ResidentType,
            t.CategoryName,
            t.BillingUnit,
            t.RentAmount,
            t.UtilitiesAmount,
            TotalAmount = t.RentAmount + t.UtilitiesAmount,
            IsFree = (t.RentAmount + t.UtilitiesAmount) == 0,
            t.ValidFrom,
            t.ValidTo,
            t.Note
        });
    }

    /// <summary>Добавить новый тариф или льготную категорию (доступно Администратору).</summary>
    /// <remarks>
    /// Пример запроса:
    ///
    ///     POST /api/tariffs
    ///     {
    ///       "residentType": "full_time",
    ///       "categoryName": "Очное обучение (новая льгота)",
    ///       "billingUnit": "month",
    ///       "rentAmount": 0.00,
    ///       "utilitiesAmount": 817.34,
    ///       "validFrom": "2026-09-01",
    ///       "validTo": null,
    ///       "note": "По приказу директора"
    ///     }
    /// </remarks>
    /// <response code="201">Тариф успешно создан.</response>
    /// <response code="400">Некорректные данные тарифа.</response>
    [HttpPost]
    [Authorize(Roles = "admin,accountant")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create(TariffCreateUpdateDto dto)
    {
        var entity = new Tariff
        {
            ResidentType = dto.ResidentType,
            CategoryName = dto.CategoryName,
            BillingUnit = dto.BillingUnit,
            RentAmount = dto.RentAmount,
            UtilitiesAmount = dto.UtilitiesAmount,
            ValidFrom = dto.ValidFrom,
            ValidTo = dto.ValidTo,
            Note = dto.Note
        };
        _db.Tariffs.Add(entity);
        await _db.SaveChangesAsync();
        return CreatedAtAction(nameof(GetById), new { id = entity.Id }, entity);
    }

    /// <summary>Обновить параметры существующего тарифа.</summary>
    /// <param name="id">ID редактируемого тарифа.</param>
    /// <param name="dto">Новые значения тарифа.</param>
    /// <response code="204">Тариф успешно обновлен.</response>
    /// <response code="404">Тариф не найден.</response>
    [HttpPut("{id:int}")]
    [Authorize(Roles = "admin,accountant")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(uint id, TariffCreateUpdateDto dto)
    {
        var entity = await _db.Tariffs.FindAsync(id);
        if (entity is null) return NotFound($"Тариф с ID {id} не найден.");

        entity.ResidentType = dto.ResidentType;
        entity.CategoryName = dto.CategoryName;
        entity.BillingUnit = dto.BillingUnit;
        entity.RentAmount = dto.RentAmount;
        entity.UtilitiesAmount = dto.UtilitiesAmount;
        entity.ValidFrom = dto.ValidFrom;
        entity.ValidTo = dto.ValidTo;
        entity.Note = dto.Note;

        await _db.SaveChangesAsync();
        return NoContent();
    }

    /// <summary>Удалить тариф (только если на него не ссылаются жильцы и начисления).</summary>
    /// <param name="id">ID удаляемого тарифа.</param>
    /// <response code="204">Тариф успешно удален.</response>
    /// <response code="404">Тариф не найден.</response>
    /// <response code="409">Удаление невозможно: тариф используется в таблицах residents или charges (ON DELETE RESTRICT).</response>
    [HttpDelete("{id:int}")]
    [Authorize(Roles = "admin,accountant")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(uint id)
    {
        var entity = await _db.Tariffs.FindAsync(id);
        if (entity is null) return NotFound($"Тариф с ID {id} не найден.");
        _db.Tariffs.Remove(entity);
        try
        {
            await _db.SaveChangesAsync();
            return NoContent();
        }
        catch (DbUpdateException)
        {
            return Conflict("Нельзя удалить тариф: на него ссылаются жильцы или начисления.");
        }
    }
}
