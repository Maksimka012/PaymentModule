using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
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
[Authorize(Roles = "admin")]
[Route("api/[controller]")]
[Produces("application/json")]
public class UsersController : ControllerBase
{
    private readonly DormitoryPaymentsContext _db;
    private readonly IConfiguration _config;
    private readonly IHttpClientFactory _httpClientFactory;

    public UsersController(
        DormitoryPaymentsContext db,
        IConfiguration config,
        IHttpClientFactory httpClientFactory)
    {
        _db = db;
        _config = config;
        _httpClientFactory = httpClientFactory;
    }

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

    /// <summary>Результат синхронизации таблицы users с внешним API.</summary>
    public record UsersSyncResultDto(int TotalReceived, int Added, int Skipped, List<string> AddedUserIds);

    private record ExternalUserItem(string IdUser, string? RoleCode);

    /// <summary>Синхронизировать список пользователей (id_user) из внешнего API в локальную таблицу users (только admin).</summary>
    /// <remarks>
    /// Запрашивает пользователей по адресу ExternalAuth:UsersEndpoint (в тестовом режиме UseMockMode = true
    /// использует демонстрационный набор записей). Уже существующие id_user пропускаются, новые добавляются
    /// с ролью student (5), accountant (3) или admin (1).
    /// </remarks>
    /// <response code="200">Синхронизация выполнена, возвращена статистика.</response>
    /// <response code="401">Требуется JWT-токен.</response>
    /// <response code="403">Доступ разрешен только роли admin.</response>
    /// <response code="503">Внешний API недоступен.</response>
    [HttpPost("sync")]
    [Authorize(Roles = "admin")]
    [ProducesResponseType(typeof(UsersSyncResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> SyncFromExternalApi()
    {
        var externalUsers = new List<ExternalUserItem>();
        var useMock = _config.GetValue<bool>("ExternalAuth:UseMockMode");

        if (useMock)
        {
            externalUsers.AddRange(new[]
            {
                new ExternalUserItem("stud_101", "student"),
                new ExternalUserItem("stud_102", "student"),
                new ExternalUserItem("empl_10", "accountant")
            });
        }
        else
        {
            var client = _httpClientFactory.CreateClient("ExternalAuth");
            var endpoint = _config["ExternalAuth:UsersEndpoint"] ?? "/api/users";

            HttpResponseMessage response;
            try
            {
                response = await client.GetAsync(endpoint);
            }
            catch (HttpRequestException)
            {
                return StatusCode(StatusCodes.Status503ServiceUnavailable,
                    "Внешний API недоступен для синхронизации пользователей.");
            }

            if (!response.IsSuccessStatusCode)
                return StatusCode((int)response.StatusCode,
                    "Внешний API вернул ошибку при получении списка пользователей.");

            using var doc = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
            if (doc.RootElement.ValueKind != JsonValueKind.Array)
                return StatusCode(StatusCodes.Status502BadGateway,
                    "Ожидался JSON-массив пользователей от внешнего API.");

            foreach (var item in doc.RootElement.EnumerateArray())
            {
                var idUser = ReadJsonString(item, "id_user", "idUser", "id");
                if (string.IsNullOrWhiteSpace(idUser)) continue;

                var roleCode = ReadJsonString(item, "role", "role_code", "type");
                externalUsers.Add(new ExternalUserItem(idUser, roleCode));
            }
        }

        var rolesByCode = await _db.Roles.ToDictionaryAsync(r => r.Code.ToLower(), r => r.Id);
        uint defaultRoleId = rolesByCode.GetValueOrDefault("student", 5u);

        var existingIds = (await _db.Users.Select(u => u.IdUser).ToListAsync())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var addedIds = new List<string>();

        foreach (var ext in externalUsers)
        {
            if (existingIds.Contains(ext.IdUser))
                continue;

            var roleKey = ext.RoleCode?.Trim().ToLower() ?? "student";
            uint roleId = rolesByCode.GetValueOrDefault(roleKey, defaultRoleId);

            _db.Users.Add(new User
            {
                IdUser = ext.IdUser,
                RoleId = roleId,
                ResidentId = null,
                IsActive = true
            });

            existingIds.Add(ext.IdUser);
            addedIds.Add(ext.IdUser);
        }

        if (addedIds.Count > 0)
            await _db.SaveChangesAsync();

        return Ok(new UsersSyncResultDto(
            TotalReceived: externalUsers.Count,
            Added: addedIds.Count,
            Skipped: externalUsers.Count - addedIds.Count,
            AddedUserIds: addedIds
        ));
    }

    private static string? ReadJsonString(JsonElement element, params string[] names)
    {
        foreach (var name in names)
        {
            if (element.TryGetProperty(name, out var prop))
                return prop.ValueKind == JsonValueKind.String ? prop.GetString() : prop.ToString();
        }
        return null;
    }
}
