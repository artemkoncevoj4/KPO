using Microsoft.EntityFrameworkCore;
using OrdersService.Application;
using OrdersService.Application.Ports;
using OrdersService.Infrastructure.Ids;
using OrdersService.Infrastructure.Persistence;
using OrdersService.Api.Middleware;
using Microsoft.OpenApi;
using OrdersService.Infrastructure.MessageBroker;

var builder = WebApplication.CreateBuilder(args);

// --- Application ---
builder.Services.AddApplication();

// --- Infrastructure ---
builder.Services.AddDbContext<OrdersDbContext>(opt =>
    opt.UseNpgsql(builder.Configuration.GetConnectionString("Orders")));

builder.Services.AddScoped<IOrderRepository,  OrderRepository>();
builder.Services.AddScoped<IOutboxRepository, OutboxRepository>();
builder.Services.AddScoped<IUnitOfWork, EfUnitOfWork>();
builder.Services.AddSingleton<IIdGenerator,   GuidIdGenerator>();
builder.Services.Configure<RabbitMqOptions>(
    builder.Configuration.GetSection(RabbitMqOptions.SectionName));
builder.Services.AddSingleton<IRabbitMqPublisher, RabbitMqPublisher>();
builder.Services.AddHostedService<OutboxPublisher>();
builder.Services.AddHostedService<PaymentResultConsumer>();
// --- Web ---
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "OrdersService", Version = "v1" });

    c.AddSecurityDefinition("UserId", new OpenApiSecurityScheme
    {
        In = ParameterLocation.Header,
        Name = "X-User-Id",
        Type = SecuritySchemeType.ApiKey,
        Description = "user_id из запроса"
    });

    c.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("UserId", document)] = []
    });
});

var app = builder.Build();

// --- Миграции при старте (для docker compose up) ---
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<OrdersDbContext>();
    await db.Database.MigrateAsync();
}

// --- Pipeline ---
app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseMiddleware<UserIdMiddleware>();

app.UseSwagger();
app.UseSwaggerUI();

app.MapControllers();
app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

app.Run();