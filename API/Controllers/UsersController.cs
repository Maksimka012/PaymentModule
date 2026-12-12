using API.Data;
using API.DTOs;
using API.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace API.Controllers;

/// <summary>
/// Привязка пользователей из внешнего API (Общей БД) к ролям и карточкам жильцов.
/// Логин, пароль и ФИО хранятся во внешнем API — здесь хранится только внешний id_user (stud_12, empl_4).
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class UsersController : ControllerBase
{
    private readonly DormitoryPaymentsContext _db;

    public UsersController(DormitoryPaymentsContext db) => _db = db;

    /// <summary>Получить список всех пользователей, зарегистрированных в модуле оплаты.</summary>
    /// <response code="200">Список пользователей с их ролями и привязкой к жильцам.</response>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll()
    {
        var users = await _db.Users
            .Include(u => u.Role)
            .Select(u => new
            {
                u.IdUser,
                u.RoleId,
                RoleCode = u.Role.Code,
                RoleName = u.Role.Name,
                u.ResidentId,
                u.IsActive,
                u.CreatedAt
            })
            .ToListAsync();
        return Ok(users);
    }

    /// <summary>Найти пользователя по его внешнему идентификатору id_user.</summary>
    /// <param name="idUser">Строковый ID из внешней БД (например, stud_12 или empl_4).</param>
    /// <response code="200">Пользователь найден.</response>
    /// <response code="404">Пользователь с таким id_user не найден.</response>
    [HttpGet("{idUser}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(string idUser)
    {
        var user = await _db.Users
            .Include(u => u.Role)
            .Where(u => u.IdUser == idUser)
            .Select(u => new
            {
                u.IdUser,
                u.RoleId,
                RoleCode = u.Role.Code,
                RoleName = u.Role.Name,
                u.ResidentId,
                u.IsActive,
                u.CreatedAt
            })
            .FirstOrDefaultAsync();
        return user is null ? NotFound($"Пользователь '{idUser}' не найден.") : Ok(user);
    }

    /// <summary>Зарегистрировать пользователя из внешнего API в модуле оплаты.</summary>
    /// <remarks>
    /// Пример привязки студента:
    ///
    ///     POST /api/users
    ///     {
    ///       "idUser": "stud_12",
    ///       "roleId": 5,
    ///       "residentId": 1,
    ///       "isActive": true
    ///     }
    /// </remarks>
    /// <response code="201">Пользователь успешно добавлен.</response>
    /// <response code="409">Пользователь с таким id_user уже существует.</response>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(UserCreateDto dto)
    {
        if (await _db.Users.AnyAsync(u => u.IdUser == dto.IdUser))
            return Conflict($"Пользователь с id_user '{dto.IdUser}' уже существует.");

        var user = new User
        {
            IdUser = dto.IdUser,
            RoleId = dto.RoleId,
            ResidentId = dto.ResidentId,
            IsActive = dto.IsActive
        };
        _db.Users.Add(user);
        await _db.SaveChangesAsync();
        return CreatedAtAction(nameof(GetById), new { idUser = user.IdUser }, user);
    }

    /// <summary>Обновить роль, статус активности или привязку к жильцу.</summary>
    /// <param name="idUser">Внешний id_user пользователя.</param>
    /// <param name="dto">Обновленные параметры.</param>
    /// <response code="204">Данные пользователя обновлены.</response>
    /// <response code="404">Пользователь не найден.</response>
    [HttpPut("{idUser}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(string idUser, UserUpdateDto dto)
    {
        var user = await _db.Users.FindAsync(idUser);
        if (user is null) return NotFound($"Пользователь '{idUser}' не найден.");

        user.RoleId = dto.RoleId;
        user.ResidentId = dto.ResidentId;
        user.IsActive = dto.IsActive;

        await _db.SaveChangesAsync();
        return NoContent();
    }

    /// <summary>Удалить пользователя из модуля оплаты (история начислений и проверок сохранится благодаря ON DELETE SET NULL).</summary>
    /// <param name="idUser">Внешний id_user удаляемого пользователя.</param>
    /// <response code="204">Пользователь удален.</response>
    /// <response code="404">Пользователь не найден.</response>
    [HttpDelete("{idUser}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(string idUser)
    {
        var user = await _db.Users.FindAsync(idUser);
        if (user is null) return NotFound($"Пользователь '{idUser}' не найден.");
        _db.Users.Remove(user);
        await _db.SaveChangesAsync();
        return NoContent();
    }
}
