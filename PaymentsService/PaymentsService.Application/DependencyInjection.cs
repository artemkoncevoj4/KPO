using Microsoft.Extensions.DependencyInjection;
using PaymentsService.Application.Services;

namespace PaymentsService.Application;

/// <summary>
/// Регистрация зависимостей слоя Application в DI-контейнере.
/// </summary>
public static class DependencyInjection
{
    /// <summary>Добавляет сервисы (use cases) слоя Application.</summary>
    /// <param name="services">Коллекция сервисов.</param>
    /// <returns>Та же коллекция для цепочки вызовов.</returns>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<CreatePaymentService>();
        services.AddScoped<CompletePaymentService>();
        services.AddScoped<GetPaymentByIdService>();    
        services.AddScoped<ProcessPaymentService>();      
        return services;
    }
}