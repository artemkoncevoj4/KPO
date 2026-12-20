using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using PaymentsService.Api.Middleware;
using PaymentsService.Application;
using PaymentsService.Infrastructure;
using PaymentsService.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

// ── Транспорт ────────────────────────────────────────────
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new()
    {
        Title = "PaymentsService API",
        Version = "v1",
        Description = "Микросервис платежей (KPO)"
    });
});

// ── Слои приложения ──────────────────────────────────────
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

// ── Healthcheck ──────────────────────────────────────────
// Вариант А: пакет AspNetCore.HealthChecks.NpgSql (если поставился)
builder.Services.AddHealthChecks()
    .AddNpgSql(
        connectionString: builder.Configuration.GetConnectionString("PaymentsDb")!,
        name: "payments-db",
        tags: new[] { "db", "postgres" });

var app = builder.Build();

// ── Middleware ───────────────────────────────────────────
app.UseMiddleware<ExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "PaymentsService API v1");
        c.RoutePrefix = "swagger"; // UI доступен по /swagger
    });
}

app.MapControllers();
app.MapHealthChecks("/health");

app.Run();