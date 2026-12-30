using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace SampSharp.Entities.SAMP.Streaming;

/// <summary>
/// Extension methods for enabling dynamic objects.
/// </summary>
public static class DynamicObjectExtensions
{
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Adds <see cref="IDynamicObjectService" />.
        /// </summary>
        public IServiceCollection AddDynamicObjects(Action<DynamicObjectOptions>? configure = null)
        {
            services.AddOptions<DynamicObjectOptions>();
            if (configure is not null)
            {
                services.Configure(configure);
            }

            services.TryAddSingleton<IObjectCapacity, ObjectCapacity>();
            services.AddStreamLayer<DynamicObjectStreamer>();
            services.TryAddSingleton<IDynamicObjectService>(x => x.GetRequiredService<DynamicObjectStreamer>());

            if (services.All(x => x.ServiceType != typeof(DynamicObjectSystem)))
            {
                services.AddSystem<DynamicObjectSystem>();
            }

            return services;
        }
    }

    extension(IEcsHostBuilder builder)
    {
        /// <summary>
        /// Enables dynamic objects.
        /// </summary>
        public IEcsHostBuilder UseDynamicObjects(Action<DynamicObjectOptions>? configure = null)
        {
            return builder.ConfigureServices(services => services.AddDynamicObjects(configure));
        }
    }
}
