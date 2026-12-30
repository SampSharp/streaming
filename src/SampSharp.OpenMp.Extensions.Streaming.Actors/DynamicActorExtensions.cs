using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace SampSharp.Entities.SAMP.Streaming;

/// <summary>
/// Extension methods for enabling dynamic actors.
/// </summary>
public static class DynamicActorExtensions
{
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Adds <see cref="IDynamicActorService" />.
        /// </summary>
        public IServiceCollection AddDynamicActors(Action<DynamicActorOptions>? configure = null)
        {
            services.AddOptions<DynamicActorOptions>();
            if (configure is not null)
            {
                services.Configure(configure);
            }

            services.TryAddSingleton<IActorCapacity, ActorCapacity>();
            services.TryAddSingleton<IActorNetwork, ActorNetwork>();
            services.AddStreamLayer<DynamicActorStreamer>();
            services.TryAddSingleton<IDynamicActorService>(x => x.GetRequiredService<DynamicActorStreamer>());

            if (services.All(x => x.ServiceType != typeof(DynamicActorSystem)))
            {
                services.AddSystem<DynamicActorSystem>();
                services.AddSystem<ActorShowFilter>();
            }

            return services;
        }
    }

    extension(IEcsHostBuilder builder)
    {
        /// <summary>
        /// Enables dynamic actors.
        /// </summary>
        public IEcsHostBuilder UseDynamicActors(Action<DynamicActorOptions>? configure = null)
        {
            return builder.ConfigureServices(services => services.AddDynamicActors(configure));
        }
    }
}
