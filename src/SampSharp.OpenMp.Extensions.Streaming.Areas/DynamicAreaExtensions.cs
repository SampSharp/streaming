using Microsoft.Extensions.DependencyInjection;

namespace SampSharp.Entities.Extensions.Streaming;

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
            services.AddStreamLayer<DynamicAreaStreamer, IDynamicAreaService>();

            // Adding a system twice would invoke its events twice.
            if (services.All(x => x.ServiceType != typeof(DynamicAreaSystem)))
            {
                services.AddSystem<DynamicAreaSystem>();
            }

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
