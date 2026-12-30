using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace SampSharp.Entities.SAMP.Streaming;

/// <summary>
/// Extension methods for enabling dynamic areas.
/// </summary>
public static class DynamicAreaExtensions
{
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Adds <see cref="IDynamicAreaService" />.
        /// </summary>
        public IServiceCollection AddDynamicAreas()
        {
            services.AddStreamLayer<DynamicAreaStreamer>();

            // Adding a system twice would invoke its events twice.
            if (services.All(x => x.ServiceType != typeof(DynamicAreaSystem)))
            {
                services.AddSystem<DynamicAreaSystem>();
            }

            services.TryAddSingleton<IDynamicAreaService>(x => x.GetRequiredService<DynamicAreaStreamer>());
            return services;
        }
    }

    extension(IEcsHostBuilder builder)
    {
        /// <summary>
        /// Enables dynamic areas.
        /// </summary>
        public IEcsHostBuilder UseDynamicAreas()
        {
            return builder.ConfigureServices(services => services.AddDynamicAreas());
        }
    }
}
