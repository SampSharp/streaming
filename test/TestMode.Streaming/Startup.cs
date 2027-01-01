using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SampSharp.Entities;
using SampSharp.Entities.SAMP.Commands;
using SampSharp.Entities.Extensions.Streaming;
using SampSharp.OpenMp.Core;

namespace TestMode.Streaming;

public class Startup : IEcsStartup
{
    public void Initialize(IStartupContext context)
    {
        context.UseEntities()
            .UseCommands()
            // A low limit, so the limit and the priority are easy to see.
            .UseDynamicObjects(o => o.MaxStreamedPerPlayer = 300)
            .UseDynamicActors()
            .UseDynamicAreas()
            .UseDynamicPickups()
            .UseDynamicTextLabels()
            .UseDynamicCheckpoints()
            .UseDynamicMapIcons();
    }

    public void ConfigureServices(IServiceCollection services, IConfiguration configuration)
    {
    }

    public void Configure(IEcsBuilder builder)
    {
    }
}
