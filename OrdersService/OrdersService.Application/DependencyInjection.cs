using Microsoft.Extensions.DependencyInjection;
using OrdersService.Application.UseCases;

namespace OrdersService.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<CreateOrderUseCase>();
        services.AddScoped<ListOrdersUseCase>();
        services.AddScoped<GetOrderUseCase>();
        services.AddScoped<ProcessPaymentResultUseCase>();
        return services;
    }
}