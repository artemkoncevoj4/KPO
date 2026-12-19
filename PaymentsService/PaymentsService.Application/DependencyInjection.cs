// PaymentsService.Application/DependencyInjection.cs
using Microsoft.Extensions.DependencyInjection;
using PaymentsService.Application.Services;

namespace PaymentsService.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<CreatePaymentService>();
        services.AddScoped<CompletePaymentService>();
        return services;
    }
}