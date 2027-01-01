using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace SampSharp.Entities.Extensions.Streaming;

/// <summary>
/// Extension methods for enabling dynamic 3D text labels.
/// </summary>
public static class DynamicTextLabelExtensions
{
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Adds <see cref="IDynamicTextLabelService" />.
        /// </summary>
        public IServiceCollection AddDynamicTextLabels(Action<DynamicTextLabelOptions>? configure = null)
        {
            services.AddOptions<DynamicTextLabelOptions>();
            if (configure is not null)
            {
                services.Configure(configure);
            }

            services.TryAddSingleton<ITextLabelCapacity, TextLabelCapacity>();
            services.AddStreamLayer<DynamicTextLabelStreamer, IDynamicTextLabelService>();
            return services;
        }
    }

    extension(IEcsHostBuilder builder)
    {
        /// <summary>
        /// Enables dynamic 3D text labels.
        /// </summary>
        public IEcsHostBuilder UseDynamicTextLabels(Action<DynamicTextLabelOptions>? configure = null)
        {
            return builder.ConfigureServices(services => services.AddDynamicTextLabels(configure));
        }
    }
}
