using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace SampSharp.Entities.SAMP.Streaming;

/// <summary>
/// Extension methods for enabling dynamic pickups.
/// </summary>
public static class DynamicPickupExtensions
{
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Adds <see cref="IDynamicPickupService" />.
        /// </summary>
        public IServiceCollection AddDynamicPickups(Action<DynamicPickupOptions>? configure = null)
        {
            services.AddOptions<DynamicPickupOptions>();
            if (configure is not null)
            {
                services.Configure(configure);
            }

            services.TryAddSingleton<IPickupCapacity, PickupCapacity>();
            services.AddStreamLayer<DynamicPickupStreamer>();
            services.TryAddSingleton<IDynamicPickupService>(x => x.GetRequiredService<DynamicPickupStreamer>());

            if (services.All(x => x.ServiceType != typeof(DynamicPickupSystem)))
            {
                services.AddSystem<DynamicPickupSystem>();
            }
            return services;
        }
    }

    extension(IEcsHostBuilder builder)
    {
        /// <summary>
        /// Enables dynamic pickups.
        /// </summary>
        public IEcsHostBuilder UseDynamicPickups(Action<DynamicPickupOptions>? configure = null)
        {
            return builder.ConfigureServices(services => services.AddDynamicPickups(configure));
        }
    }
}
