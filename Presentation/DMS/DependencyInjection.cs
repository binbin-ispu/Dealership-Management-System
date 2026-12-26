using BLL.Services;
using DMS.ViewModels;
using DMS.Views;
using Interfaces.Services;

namespace DMS;

public static class DependencyInjection
{
    public static IServiceCollection AddServices(this IServiceCollection services)
    {
        services.AddScoped<IDatabaseService, DatabaseService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<ICatalogService, CatalogService>();
        services.AddScoped<IDirectoryService, DirectoryService>();
        services.AddScoped<ICreditService, CreditService>();
        services.AddScoped<IOrderService, OrderService>();
        services.AddScoped<IReportService, ReportService>();
        services.AddScoped<PdfDocuments>();
        services.AddScoped<Notice>();
        services.AddScoped<CatalogViewModel>();
        services.AddScoped<DirectoryViewModel>();
        services.AddScoped<OrderViewModel>();
        services.AddScoped<ReportViewModel>();
        services.AddScoped<MainViewModel>();
        services.AddScoped<MainView>();
        return services;
    }
}

