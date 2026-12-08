using System.Text;
using Inventory.System.Application;
using Inventory.System.Application.Interfaces.Authentication;
using Inventory.System.Application.Interfaces.Notifications;
using Inventory.System.Infrastructure.Options;
using Inventory.System.Application.Interfaces.Persistence;
using Inventory.System.Application.Interfaces.Reports;
using Inventory.System.Infrastructure.Persistence;
using Inventory.System.Infrastructure.Persistence.Repositories;
using Inventory.System.Infrastructure.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Inventory.System.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException("Connection string 'DefaultConnection' is missing.");

        services.AddSingleton(_ => NpgsqlDataSource.Create(connectionString));

        services.AddScoped<DbSession>();
        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<DbSession>());
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IUserSessionRepository, UserSessionRepository>();
        services.AddScoped<IProductRepository, ProductRepository>();
        services.AddScoped<IInventoryRepository, InventoryRepository>();
        services.AddScoped<IStockCountRepository, StockCountRepository>();
        services.AddScoped<ICashRepository, CashRepository>();
        services.AddScoped<ISaleRepository, SaleRepository>();
        services.AddScoped<IPushSubscriptionRepository, PushSubscriptionRepository>();
        services.AddScoped<IDashboardRepository, DashboardRepository>();
        services.AddScoped<IReportScheduleRepository, ReportScheduleRepository>();

        services.AddOptions<JwtOptions>()
            .Bind(configuration.GetSection(JwtOptions.SectionName))
            .Validate(o => !string.IsNullOrWhiteSpace(o.Issuer), "Jwt:Issuer is required.")
            .Validate(o => !string.IsNullOrWhiteSpace(o.Audience), "Jwt:Audience is required.")
            .Validate(o => Encoding.UTF8.GetByteCount(o.SigningKey) >= 32, "Jwt:SigningKey must be at least 32 bytes.")
            .Validate(o => o.AccessTokenMinutes is >= 1 and <= 60, "Jwt:AccessTokenMinutes must be between 1 and 60.")
            .ValidateOnStart();

        // Push is optional: with no keys the API works and sends no notifications
        services.AddOptions<PushOptions>()
            .Bind(configuration.GetSection(PushOptions.SectionName))
            .Validate(o => o.IsConfigured || o.IsEmpty, "Push:Subject, Push:PublicKey and Push:PrivateKey must be all set or all empty.")
            .ValidateOnStart();
        services.AddHttpClient<IPushNotifier, WebPushNotifier>();

        // Email is optional: with no account the API works and every scheduled report is saved as failed
        services.AddOptions<BrevoOptions>()
            .Bind(configuration.GetSection(BrevoOptions.SectionName))
            .Validate(o => o.IsConfigured || o.IsEmpty, "Brevo:ApiKey, Brevo:SenderEmail and Brevo:SenderName must be all set or all empty.")
            .ValidateOnStart();
        services.AddHttpClient<IReportEmailSender, BrevoReportEmailSender>(client => client.Timeout = TimeSpan.FromSeconds(25));

        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IHashService, HashService>();
        services.AddSingleton<ITokenService, TokenService>();
        services.AddSingleton<IStockMovementReportBuilder, ExcelStockMovementReportBuilder>();

        return services;
    }
}
