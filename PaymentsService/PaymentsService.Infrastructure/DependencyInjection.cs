using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PaymentsService.Application.Interfaces;
using PaymentsService.Infrastructure.Messaging;
using PaymentsService.Infrastructure.Persistence;
using PaymentsService.Infrastructure.Persistence.Repositories;

namespace PaymentsService.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services, IConfiguration config)
    {
        services.AddDbContext<PaymentsDbContext>(options =>
            options.UseNpgsql(config.GetConnectionString("PaymentsDb")));

        services.AddScoped<IPaymentRepository, PaymentRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IMessageBus, LoggingMessageBus>(); // позже → RabbitMqMessageBus

        return services;
    }
}