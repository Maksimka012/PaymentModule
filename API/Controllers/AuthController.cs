using System.IdentityModel.Tokens.Jwt;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using API.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace API.Controllers;

/// <summary>Авторизация через внешний API и выпуск JWT-токенов модуля оплаты.</summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class AuthController : ControllerBase
{
    private readonly DormitoryPaymentsContext _db;
    private readonly IConfiguration _config;
    private readonly IHttpClientFactory _httpClientFactory;

    public AuthController(
        DormitoryPaymentsContext db,
        IConfiguration config,
        IHttpClientFactory httpClientFactory)
    {
        _db = db;
        _config = config;
        _httpClientFactory = httpClientFactory;
    }

    /// <summary>Учетные данные для входа (проверяются во внешнем API).</summary>
    public record LoginRequestDto(string Login, string Password);

    /// <summary>Ответ при успешном входе: JWT-токен и права пользователя в модуле оплаты.</summary>
    public record LoginResponseDto(string Token, DateTime ExpiresAt, string IdUser, string Role, uint? ResidentId);

    /// <summary>Войти в систему и получить JWT-токен.</summary>
    /// <remarks>
    /// Логин и пароль отправляются во внешний API. При успешной проверке внешний API возвращает id_user,
    /// по которому модуль оплаты определяет роль (admin / accountant / student) и resident_id, после чего выпускает JWT.
    ///
    /// В тестовом режиме (ExternalAuth:UseMockMode = true) передайте существующий id_user в поле login (например, "empl_4" или "stud_12").
    /// </remarks>
    /// <response code="200">Успешный вход, возвращен JWT-токен.</response>
    /// <response code="401">Неверный логин или пароль во внешнем API.</response>
    /// <response code="403">Пользователь не зарегистрирован в модуле оплаты или отключен (is_active = 0).</response>
    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(LoginResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Login(LoginRequestDto dto)
    {
        string? externalUserId;
        var useMock = _config.GetValue<bool>("ExternalAuth:UseMockMode");

        if (useMock)
        {
            // Тестовый режим до подключения реального внешнего API
            externalUserId = dto.Login;
        }
        else
        {
            var client = _httpClientFactory.CreateClient("ExternalAuth");
            var loginEndpoint = _config["ExternalAuth:LoginEndpoint"] ?? "/api/auth/login";

            HttpResponseMessage response;
            try
            {
                response = await client.PostAsJsonAsync(loginEndpoint, new
                {
                    login = dto.Login,
                    password = dto.Password
                });
            }
            catch (HttpRequestException)
            {
                return StatusCode(StatusCodes.Status503ServiceUnavailable,
                    "Внешний сервис авторизации временно недоступен.");
            }

            if (!response.IsSuccessStatusCode)
                return Unauthorized("Неверный логин или пароль.");

            using var doc = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
            externalUserId = ExtractExternalId(doc.RootElement);

            if (string.IsNullOrWhiteSpace(externalUserId))
                return StatusCode(StatusCodes.Status502BadGateway,
                    "Внешний API не вернул идентификатор пользователя (id_user / id).");
        }

        // Ищем пользователя в нашей БД по внешнему id_user
        var user = await _db.Users
            .Include(u => u.Role)
            .FirstOrDefaultAsync(u => u.IdUser == externalUserId);

        if (user is null || user.IsActive != true)
            return StatusCode(StatusCodes.Status403Forbidden,
                "Пользователь не зарегистрирован в модуле оплаты общежития или деактивирован.");

        // Генерируем собственный JWT-токен модуля оплаты
        var jwt = _config.GetSection("Jwt");
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt["Key"]!));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var expires = DateTime.UtcNow.AddMinutes(double.Parse(jwt["ExpireMinutes"] ?? "120"));

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.IdUser),
            new(ClaimTypes.NameIdentifier, user.IdUser),
            new(ClaimTypes.Role, user.Role.Code)
        };

        if (user.ResidentId.HasValue)
            claims.Add(new Claim("resident_id", user.ResidentId.Value.ToString()));

        var token = new JwtSecurityToken(
            issuer: jwt["Issuer"],
            audience: jwt["Audience"],
            claims: claims,
            expires: expires,
            signingCredentials: creds
        );

        var tokenString = new JwtSecurityTokenHandler().WriteToken(token);
        return Ok(new LoginResponseDto(tokenString, expires, user.IdUser, user.Role.Code, user.ResidentId));
    }

    /// <summary>Проверить текущий JWT-токен и получить данные авторизованного пользователя.</summary>
    /// <response code="200">Токен действителен.</response>
    /// <response code="401">Токен отсутствует или просрочен.</response>
    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public IActionResult Me()
    {
        return Ok(new
        {
            IdUser = User.FindFirstValue(ClaimTypes.NameIdentifier),
            Role = User.FindFirstValue(ClaimTypes.Role),
            ResidentId = User.FindFirstValue("resident_id")
        });
    }

    private static string? ExtractExternalId(JsonElement root)
    {
        foreach (var prop in new[] { "id_user", "idUser", "id" })
        {
            if (root.TryGetProperty(prop, out var val))
                return val.ValueKind == JsonValueKind.String ? val.GetString() : val.ToString();
        }
        return null;
    }
}