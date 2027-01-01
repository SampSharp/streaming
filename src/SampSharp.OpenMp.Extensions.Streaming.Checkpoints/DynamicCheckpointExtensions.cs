using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace SampSharp.Entities.Extensions.Streaming;

/// <summary>
/// Extension methods for enabling dynamic checkpoints.
/// </summary>
public static class DynamicCheckpointExtensions
{
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Adds <see cref="IDynamicCheckpointService" />.
        /// </summary>
        public IServiceCollection AddDynamicCheckpoints(Action<DynamicCheckpointOptions>? configure = null)
        {
            services.AddOptions<DynamicCheckpointOptions>();
            if (configure is not null)
            {
                services.Configure(configure);
            }

            services.AddStreamLayer<DynamicCheckpointStreamer>();
            services.AddStreamLayer<DynamicRaceCheckpointStreamer>();
            services.TryAddSingleton<IDynamicCheckpointService, DynamicCheckpointService>();

            if (services.All(x => x.ServiceType != typeof(DynamicCheckpointSystem)))
            {
                services.AddSystem<DynamicCheckpointSystem>();
            }

            return services;
        }
    }

    extension(IEcsHostBuilder builder)
    {
        /// <summary>
        /// Enables dynamic checkpoints.
        /// </summary>
        public IEcsHostBuilder UseDynamicCheckpoints(Action<DynamicCheckpointOptions>? configure = null)
        {
            return builder.ConfigureServices(services => services.AddDynamicCheckpoints(configure));
        }
    }
}
