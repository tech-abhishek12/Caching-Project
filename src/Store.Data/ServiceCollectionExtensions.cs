using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Store.Data.Caching;
using Store.Data.Database;
using Store.Data.Repositories;

namespace Store.Data;

public static class ServiceCollectionExtensions
{
    /// <summary>Registers the repositories with caching. They hold no per-request state, so they are singletons.</summary>
    public static IServiceCollection AddStoreData(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("StoreDb")
            ?? throw new InvalidOperationException("The connection string 'StoreDb' is missing.");

        services.AddOptions<CacheOptions>()
            .Bind(configuration.GetSection(CacheOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddMemoryCache();
        services.AddSingleton<ProductCache>();

        services.AddSingleton(new SqlConnectionFactory(connectionString));
        services.AddSingleton<DatabaseInitializer>();

        services.AddSingleton<ProductRepository>();
        services.AddSingleton<IProductRepository>(provider => new CachedProductRepository(
            provider.GetRequiredService<ProductRepository>(), provider.GetRequiredService<ProductCache>()));

        services.AddSingleton<OrderRepository>();
        services.AddSingleton<IOrderRepository>(provider => new CacheClearingOrderRepository(
            provider.GetRequiredService<OrderRepository>(), provider.GetRequiredService<ProductCache>()));

        return services;
    }
}
