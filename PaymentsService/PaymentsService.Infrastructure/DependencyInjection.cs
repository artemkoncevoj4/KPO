using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PaymentsService.Application.Interfaces;
using PaymentsService.Infrastructure.Messaging;
using PaymentsService.Infrastructure.Persistence;
using PaymentsService.Infrastructure.Persistence.Repositories;

namespace PaymentsService.Infrastructure;

/// <summary>Регистрация зависимостей слоя Infrastructure в DI-контейнере.</summary>
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services, IConfiguration config)
    {
        services.Configure<RabbitMqOptions>(config.GetSection(RabbitMqOptions.SectionName));

        services.AddDbContext<PaymentsDbContext>(options =>
            options.UseNpgsql(config.GetConnectionString("PaymentsDb")));

        services.AddScoped<IAccountRepository, AccountRepository>();
        services.AddScoped<IBalanceTransactionRepository, BalanceTransactionRepository>();
        services.AddScoped<IProcessedPaymentRepository, ProcessedPaymentRepository>();
        services.AddScoped<IInboxRepository, InboxRepository>();
        services.AddScoped<IOutboxRepository, OutboxRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        // RabbitMQ: singleton publisher (один connection/channel)
        services.AddSingleton<IRabbitMqPublisher, RabbitMqPublisher>();

        // Фоновые процессы
        services.AddHostedService<OutboxPublisher>();
        services.AddHostedService<OrderPaymentConsumer>();

        return services;
    }
}