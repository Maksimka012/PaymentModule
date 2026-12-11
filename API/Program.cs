using API.Data;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
var connStr = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<DormitoryPaymentsContext>(options =>
    options.UseMySql(connStr, ServerVersion.Parse("8.0.43-mysql")));
var app = builder.Build();

app.MapGet("/", () => "Hello World!");
app.MapGet("/api/health/db", async (DormitoryPaymentsContext db) => new
{
    roles = await db.Roles.CountAsync(),
    tariffs = await db.Tariffs.CountAsync(),
    queue = await db.HousingQueues.CountAsync()
});
//Что-то поделал и сделал
//Много делал
app.Run();
