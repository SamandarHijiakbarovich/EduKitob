using EduKitob.Application.Services.Interfaces;
using EduKitob.Infrastructure.Data;
using EduKitob.Infrastructure.Repositories;
using EduKitob.Infrastructure.Services;
using EduKitob.Infrastructure.Services.Delivery;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace EduKitob.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        services.AddDbContext<AppDbContext>(opts =>
            opts.UseSqlServer(config.GetConnectionString("DefaultConnection"),
                sql => sql.MigrationsAssembly(typeof(AppDbContext).Assembly.FullName)));

        services.AddScoped(typeof(IRepository<>), typeof(Repository<>));

        services.AddScoped<JwtService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IBookService, BookService>();
        services.AddScoped<IOrderService, OrderService>();
        services.AddSingleton<BotStateService>();
        services.AddScoped<TelegramBotService>();
        services.AddHostedService<TelegramBotPollingService>();

        services.AddMemoryCache();
        services.AddHttpClient();
        services.AddHttpContextAccessor();
        services.AddScoped<SmsService>();
        services.AddScoped<OtpService>();
        services.AddScoped<IAuditService, AuditService>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<TrustService>();

        // Delivery providers (logistika)
        services.AddScoped<IDeliveryProvider, EmuDeliveryProvider>();
        services.AddScoped<IDeliveryProvider, BtsDeliveryProvider>();
        services.AddScoped<IDeliveryProvider, UzPostDeliveryProvider>();
        services.AddScoped<DeliveryRouter>();

        // MeaSoft Courier API
        services.AddScoped<IMeaSoftService, MeaSoftService>();
        services.AddHostedService<MeaSoftPollingService>();

        return services;
    }
}
