using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using API.Data;
using API.DTOs;
using API.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace API.Controllers;

/// <summary>
/// Регистрация оплат, загрузка чеков студентами и верификация квитанций бухгалтером.
/// Только подтвержденные чеки (isVerified = true) уменьшают долг в представлении v_resident_balances.
/// </summary>
[ApiController]
[Authorize]
[Route("api/[controller]")]
[Produces("application/json")]
public class PaymentsController : ControllerBase
{
    private readonly DormitoryPaymentsContext _db;

    public PaymentsController(DormitoryPaymentsContext db) => _db = db;

    /// <summary>Получить список всех платежей (от новых к старым).</summary>
    /// <response code="200">Список платежей успешно получен.</response>
    [HttpGet]
    [Authorize(Roles = "admin,accountant")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll()
    {
        var list = await _db.Payments
            .OrderByDescending(p => p.CreatedAt)
            .Select(p => new
            {
                p.Id,
                p.ResidentId,
                p.ChargeId,
                p.Amount,
                p.ServiceRecipient,
                p.PaymentPurpose,
                p.ReceiptNumber,
                p.ReceiptUrl,
                p.IsVerified,
                p.VerifiedByUserId,
                p.CreatedAt
            })
            .ToListAsync();
        return Ok(list);
    }

    /// <summary>Получить историю всех платежей и чеков конкретного жильца.</summary>
    /// <param name="residentId">ID жильца.</param>
    /// <response code="200">Список платежей жильца возвращен.</response>
    [HttpGet("resident/{residentId:int}")]
    [Authorize(Roles = "admin,accountant,student")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetByResident(uint residentId)
    {
        if (IsForbiddenForStudent(residentId)) return Forbid();
        var list = await _db.Payments
            .Where(p => p.ResidentId == residentId)
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync();
        return Ok(list);
    }

    /// <summary>Получить очередь непроверенных чеков для бухгалтера (isVerified = false).</summary>
    /// <remarks>Сортировка от самых старых к новым, чтобы бухгалтер обрабатывал чеки по порядку поступления.</remarks>
    /// <response code="200">Список чеков, ожидающих проверки.</response>
    [HttpGet("unverified")]
    [Authorize(Roles = "admin,accountant")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetUnverified()
    {
        var list = await _db.Payments
            .Where(p => !p.IsVerified)
            .OrderBy(p => p.CreatedAt)
            .ToListAsync();
        return Ok(list);
    }

    /// <summary>Загрузить новый чек об оплате (создается со статусом isVerified = false до проверки бухгалтером).</summary>
    /// <remarks>
    /// Пример запроса от студента:
    ///
    ///     POST /api/payments
    ///     {
    ///       "residentId": 1,
    ///       "chargeId": 5,
    ///       "amount": 1648.12,
    ///       "serviceRecipient": "Иванов Иван Иванович",
    ///       "paymentPurpose": "Плата за общежитие за Иванова Ивана Ивановича, группа ИСП-23-1",
    ///       "receiptNumber": "CHK-2026-00412",
    ///       "receiptUrl": "/uploads/receipts/chk_412.pdf"
    ///     }
    /// </remarks>
    /// <response code="201">Чек зарегистрирован и отправлен на проверку.</response>
    /// <response code="400">Некорректная сумма или данные чека.</response>
    [HttpPost]
    [Authorize(Roles = "admin,accountant,student")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create(PaymentCreateDto dto)
    {
        if (IsForbiddenForStudent(dto.ResidentId)) return Forbid();
        var payment = new Payment
        {
            ResidentId = dto.ResidentId,
            ChargeId = dto.ChargeId,
            Amount = dto.Amount,
            ServiceRecipient = dto.ServiceRecipient,
            PaymentPurpose = dto.PaymentPurpose,
            ReceiptNumber = dto.ReceiptNumber,
            ReceiptUrl = dto.ReceiptUrl,
            IsVerified = false
        };
        _db.Payments.Add(payment);
        await _db.SaveChangesAsync();
        return CreatedAtAction(nameof(GetByResident), new { residentId = payment.ResidentId }, payment);
    }

    /// <summary>Подтвердить или отклонить проверку чека (выполняет Бухгалтер).</summary>
    /// <remarks>
    /// После установки isVerified = true сумма чека автоматически учитывается в представлении v_resident_balances.
    ///
    ///     PATCH /api/payments/10/verify
    ///     {
    ///       "isVerified": true,
    ///       "verifiedByUserId": "empl_4"
    ///     }
    /// </remarks>
    /// <param name="id">ID проверяемого платежа.</param>
    /// <param name="dto">Результат проверки и id_user бухгалтера.</param>
    /// <response code="200">Статус проверки чека обновлен.</response>
    /// <response code="404">Платеж не найден.</response>
    [HttpPatch("{id:long}/verify")]
    [Authorize(Roles = "admin,accountant")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Verify(ulong id, PaymentVerifyDto dto)
    {
        var payment = await _db.Payments.FindAsync(id);
        if (payment is null) return NotFound($"Платеж с ID {id} не найден.");

        payment.IsVerified = dto.IsVerified;
        payment.VerifiedByUserId = dto.VerifiedByUserId;

        await _db.SaveChangesAsync();
        return Ok(new { payment.Id, payment.IsVerified, payment.VerifiedByUserId });
    }

    /// <summary>Удалить ошибочную запись о платеже.</summary>
    /// <param name="id">ID платежа.</param>
    /// <response code="204">Платеж удален.</response>
    /// <response code="404">Платеж не найден.</response>
    [HttpDelete("{id:long}")]
    [Authorize(Roles = "admin,accountant")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(ulong id)
    {
        var payment = await _db.Payments.FindAsync(id);
        if (payment is null) return NotFound($"Платеж с ID {id} не найден.");
        _db.Payments.Remove(payment);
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
