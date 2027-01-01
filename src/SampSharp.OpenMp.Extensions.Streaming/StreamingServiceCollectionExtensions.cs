using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace SampSharp.Entities.Extensions.Streaming;

/// <summary>
/// Extension methods for adding streaming to the services.
/// </summary>
public static class StreamingServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Adds the streaming system. It is safe to call this more than once.
        /// </summary>
        /// <param name="configure">Configures the options.</param>
        public IServiceCollection AddStreaming(Action<StreamingOptions>? configure = null)
        {
            services.AddOptions<StreamingOptions>();
            if (configure is not null)
            {
                services.Configure(configure);
            }

            services.TryAddSingleton(TimeProvider.System);

            // Adding a system twice would invoke its events twice.
            if (services.All(x => x.ServiceType != typeof(StreamingSystem)))
            {
                services.AddSystem<StreamingSystem>();
                services.AddSingleton<IStreamingService>(x => x.GetRequiredService<StreamingSystem>());
            }

            return services;
        }

        /// <summary>
        /// Adds a layer to the streaming system. It is safe to call this more than once.
        /// </summary>
        /// <typeparam name="TLayer">The type of the layer.</typeparam>
        public IServiceCollection AddStreamLayer<TLayer>() where TLayer : class, IStreamLayer
        {
            services.AddStreaming();

            if (services.All(x => x.ServiceType != typeof(TLayer)))
            {
                services.AddSingleton<TLayer>();
                services.AddSingleton<IStreamLayer>(x => x.GetRequiredService<TLayer>());
            }

            return services;
        }

        /// <summary>
        /// Adds a layer to the streaming system, which is also the implementation of a service. It is safe to call this
        /// more than once.
        /// </summary>
        /// <typeparam name="TLayer">The type of the layer.</typeparam>
        /// <typeparam name="TService">The type of the service.</typeparam>
        public IServiceCollection AddStreamLayer<TLayer, TService>()
            where TLayer : class, TService, IStreamLayer
            where TService : class
        {
            services.AddStreamLayer<TLayer>();
            services.TryAddSingleton<TService>(x => x.GetRequiredService<TLayer>());
            return services;
        }
    }
}
