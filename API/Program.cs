using System.Reflection;
using System.Text;
using System.Text.Json.Serialization;
using API.Data;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

var connStr = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<DormitoryPaymentsContext>(options =>
    options.UseMySql(connStr, ServerVersion.Parse("8.0.43-mysql")));

builder.Services.AddControllers()
    .AddJsonOptions(opt =>
        opt.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles);

// Клиент для запросов во внешний API (проверка логина и синхронизация пользователей)
builder.Services.AddHttpClient("ExternalAuth", client =>
{
    var baseUrl = builder.Configuration["ExternalAuth:BaseUrl"];
    if (!string.IsNullOrWhiteSpace(baseUrl))
        client.BaseAddress = new Uri(baseUrl);
});

// Настройка проверки JWT-токенов
var jwtSection = builder.Configuration.GetSection("Jwt");
var jwtKey = Encoding.UTF8.GetBytes(jwtSection["Key"]!);

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtSection["Issuer"],
            ValidAudience = jwtSection["Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(jwtKey)
        };
    });

builder.Services.AddAuthorization();

// Swagger / OpenAPI + кнопка Authorize (Bearer JWT) + XML-комментарии
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Dormitory Payments API",
        Version = "v1",
        Description = "REST API модуля учета оплаты проживания в студенческом общежитии "
                    + "КГАПОУ «Пермский авиационный техникум им. А.Д. Швецова». "
                    + "Поддерживает JWT-авторизацию с разграничением прав (admin, accountant, student), "
                    + "13 тарифов, выставление нескольких счетов за один месяц, проверку чеков и расчет баланса."
    });

    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Вставьте JWT-токен (без слова Bearer), полученный в POST /api/auth/login"
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            Array.Empty<string>()
        }
    });

    var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath))
        c.IncludeXmlComments(xmlPath, includeControllerXmlComments: true);
});

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "Dormitory Payments API v1");
    c.RoutePrefix = "swagger";
    c.DocumentTitle = "Dormitory Payments API — Документация";
});

app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/api/health/db", async (DormitoryPaymentsContext db) => new HealthDbStatusDto(
    await db.Roles.CountAsync(),
    await db.Tariffs.CountAsync(),
    await db.Residents.CountAsync()))
.WithTags("Health")
.WithSummary("Проверка подключения API к базе данных MySQL")
.WithDescription("Возвращает количество записей в таблицах roles, tariffs и residents.");

app.MapControllers();
app.Run();

/// <summary>Статус подключения к БД и число записей в базовых таблицах.</summary>
public record HealthDbStatusDto(int Roles, int Tariffs, int Residents);
