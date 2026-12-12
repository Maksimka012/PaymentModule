using Microsoft.AspNetCore.Authorization;
using API.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace API.Controllers;

/// <summary>
/// Справочник ролей доступа в модуле оплаты (1 — Администратор, 3 — Бухгалтер, 5 — Студент).
/// </summary>
[ApiController]
[Authorize(Roles = "admin,accountant")]
[Route("api/[controller]")]
[Produces("application/json")]
public class RolesController : ControllerBase
{
    private readonly DormitoryPaymentsContext _db;

    public RolesController(DormitoryPaymentsContext db) => _db = db;

    /// <summary>Получить список всех ролей доступа.</summary>
    /// <remarks>Возвращает 3 системные роли (admin, accountant, student) с их кодами и описанием полномочий.</remarks>
    /// <response code="200">Список ролей успешно получен.</response>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll()
    {
        var roles = await _db.Roles
            .Select(r => new { r.Id, r.Code, r.Name, r.Description })
            .ToListAsync();
        return Ok(roles);
    }

    /// <summary>Получить подробную информацию о роли по ее ID.</summary>
    /// <param name="id">Идентификатор роли (1 — admin, 3 — accountant, 5 — student).</param>
    /// <response code="200">Роль найдена.</response>
    /// <response code="404">Роль с указанным ID не найдена.</response>
    [HttpGet("{id:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(uint id)
    {
        var role = await _db.Roles
            .Where(r => r.Id == id)
            .Select(r => new { r.Id, r.Code, r.Name, r.Description })
            .FirstOrDefaultAsync();
        return role is null ? NotFound($"Роль с ID {id} не найдена.") : Ok(role);
    }
}
