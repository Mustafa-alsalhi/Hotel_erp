using HotelPro.Application.Common.Interfaces;
using HotelPro.Application.Features.Auth;
using HotelPro.Application.Features.DashboardReports;
using HotelPro.Application.Features.Finance;
using HotelPro.Application.Features.Hotel;
using HotelPro.Application.Features.HrInventory;
using HotelPro.Application.Features.Operations;
using HotelPro.Application.Features.Reservations;
using HotelPro.Infrastructure.Identity;
using HotelPro.Infrastructure.Persistence;
using HotelPro.Infrastructure.Services.Auth;
using HotelPro.Infrastructure.Services.DashboardReports;
using HotelPro.Infrastructure.Services.Finance;
using HotelPro.Infrastructure.Services.Hotel;
using HotelPro.Infrastructure.Services.HrInventory;
using HotelPro.Infrastructure.Services.Operations;
using HotelPro.Infrastructure.Services.Reservations;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace HotelPro.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseSqlServer(connectionString));

        services.AddIdentityCore<ApplicationUser>(options =>
        {
            options.Password.RequireDigit = true;
            options.Password.RequireLowercase = true;
            options.Password.RequireUppercase = true;
            options.Password.RequireNonAlphanumeric = true;
            options.Password.RequiredLength = 8;

            options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            options.Lockout.MaxFailedAccessAttempts = 5;
            options.Lockout.AllowedForNewUsers = true;

            options.User.RequireUniqueEmail = true;
        })
        .AddRoles<ApplicationRole>()
        .AddEntityFrameworkStores<ApplicationDbContext>();

        services.AddScoped<IJwtTokenService, JwtTokenService>();
        services.AddScoped<IAuditService, AuditService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IUserManagementService, UserManagementService>();

        services.AddScoped<IHotelSettingsService, HotelSettingsService>();
        services.AddScoped<IRoomService, RoomService>();
        services.AddScoped<IGuestService, GuestService>();
        services.AddScoped<IPricingService, PricingService>();
        services.AddScoped<IReservationService, ReservationService>();

        services.AddScoped<IFrontDeskService, FrontDeskService>();
        services.AddScoped<IGuestServicesService, GuestServicesService>();
        services.AddScoped<IHousekeepingService, HousekeepingService>();
        services.AddScoped<IMaintenanceService, MaintenanceService>();

        services.AddScoped<IBillingService, BillingService>();
        services.AddScoped<IFinanceService, FinanceService>();

        services.AddScoped<IHrService, HrService>();
        services.AddScoped<IInventoryProcurementService, InventoryProcurementService>();

        services.AddScoped<IDashboardService, DashboardService>();
        services.AddScoped<IReportService, ReportService>();
        services.AddScoped<INotificationService, NotificationService>();

        return services;
    }
}
