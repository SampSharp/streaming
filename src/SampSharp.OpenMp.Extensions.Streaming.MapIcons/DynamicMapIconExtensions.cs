using Microsoft.Extensions.DependencyInjection;

namespace SampSharp.Entities.Extensions.Streaming;

/// <summary>
/// Extension methods for enabling dynamic map icons.
/// </summary>
public static class DynamicMapIconExtensions
{
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Adds <see cref="IDynamicMapIconService" />.
        /// </summary>
        public IServiceCollection AddDynamicMapIcons(Action<DynamicMapIconOptions>? configure = null)
        {
            services.AddOptions<DynamicMapIconOptions>();
            if (configure is not null)
            {
                services.Configure(configure);
            }

            services.AddStreamLayer<DynamicMapIconStreamer, IDynamicMapIconService>();
            return services;
        }
    }

    extension(IEcsHostBuilder builder)
    {
        /// <summary>
        /// Enables dynamic map icons.
        /// </summary>
        public IEcsHostBuilder UseDynamicMapIcons(Action<DynamicMapIconOptions>? configure = null)
        {
            return builder.ConfigureServices(services => services.AddDynamicMapIcons(configure));
        }
    }
}
