using Microsoft.Extensions.DependencyInjection;
using PaymentsService.Application.Services;

namespace PaymentsService.Application;

/// <summary>Регистрация зависимостей слоя Application в DI-контейнере.</summary>
public static class DependencyInjection
{
    /// <summary>Добавляет сервисы (use cases) слоя Application.</summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<CreateAccountService>();
        services.AddScoped<DepositService>();
        services.AddScoped<GetBalanceService>();
        services.AddScoped<ProcessOrderPaymentService>();
        return services;
    }
}