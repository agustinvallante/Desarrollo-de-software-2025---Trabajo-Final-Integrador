
using Microsoft.EntityFrameworkCore;
using Dsw2025Tpi.Data;
using Dsw2025Tpi.Domain.Entities;
using Dsw2025Tpi.Data.Helpers;
using Dsw2025Tpi.Domain.Interfaces;
using Dsw2025Tpi.Data.Repositories;
using Dsw2025Tpi.Application.Services;

namespace Dsw2025Ej15.Api.Configurations;

public static class DomainServicesConfigurationExtension
{
    public static IServiceCollection AddDomainServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<Dsw2025TpiContext>(options =>
        {
            options.UseSqlServer(configuration.GetConnectionString("Dsw2025TpiEntities"));
            options.UseSeeding((c, t) =>
            {
                //((Dsw2025TpiContext)c).Seedwork<Category>("Sources\\categories.json");
                //(Dsw2025TpiContext)c).Seedwork<SubCategory>("Sources\\sub-categories.json");
                ((Dsw2025TpiContext)c).Seedwork<Customer>("Sources\\Customers.json");
                //((Dsw2025TpiContext)c).Seedwork<Product>("Sources\\products.json");
            });
        });

        services.AddScoped<IRepository, EfRepository>();
        services.AddTransient<ProductsManagementService>();
        services.AddTransient<OrderManagementService>();

        return services;
    }
}
