using DAL;
using DAL.Repositories;
using Interfaces;
using Interfaces.DTO;
using Interfaces.Repository;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace BLL;

public static class DependencyInjection
{
    public static IServiceCollection AddRepositories(this IServiceCollection services, Settings settings)
    {
        services.AddSingleton(settings);
        services.AddDbContext<DmsDbContext>(o => o.UseSqlServer(settings.ConnectionString));
        services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
        services.AddScoped<ICarRepository, CarRepository>();
        services.AddScoped<IOrderRepository, OrderRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        return services;
    }
}
