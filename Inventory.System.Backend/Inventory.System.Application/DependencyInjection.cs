using Inventory.System.Application.Interfaces.Services;
using Inventory.System.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Inventory.System.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IProductService, ProductService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<IInventoryService, InventoryService>();
        services.AddScoped<IStockCountService, StockCountService>();
        services.AddScoped<ICashService, CashService>();
        services.AddScoped<ISaleService, SaleService>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<IDashboardService, DashboardService>();
        services.AddScoped<IReportScheduleService, ReportScheduleService>();
        services.AddScoped<IReportRunService, ReportRunService>();
        // Singleton: the phone and the computer arrive in different requests
        services.AddSingleton<IScanRelay, ScanRelay>();
        return services;
    }
}
