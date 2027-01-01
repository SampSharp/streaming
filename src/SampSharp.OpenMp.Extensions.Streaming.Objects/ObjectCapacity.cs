using SampSharp.Entities.SAMP;
using SampSharp.OpenMp.Core.Api;

namespace SampSharp.Entities.Extensions.Streaming;

internal interface IObjectCapacity
{
    int GetFreeSlots(Player player);
}

// open.mp returns nothing when a pool is full, so the room has to be checked before an object is created.
internal sealed class ObjectCapacity : IObjectCapacity
{
    // Object 0 is not used.
    private const int Limit = 1999;
    private const int Limit037 = 999;

    private readonly IObjectsComponent _objects;
    private readonly int _limit;

    public ObjectCapacity(SampSharpEnvironment environment)
    {
        _objects = environment.Components.QueryComponent<IObjectsComponent>();

        unsafe
        {
            var config = environment.Core.GetConfig();
            var artwork = config.GetBool("artwork.enable");
            var allow037 = config.GetBool("network.allow_037_clients");

            // The same condition as open.mp uses to limit the pool for 0.3.7 clients.
            var compatible = !artwork.HasValue || !artwork.Value || (allow037.HasValue && allow037.Value);
            _limit = compatible ? Limit037 : Limit;
        }
    }

    public int GetFreeSlots(Player player)
    {
        unsafe
        {
            IPlayer native = player;
            if (!native.TryQueryExtension<IPlayerObjectData>(out var data))
            {
                return 0;
            }

            // Global objects and the objects of a player share their ids.
            var used = (int)_objects.AsPool().Count() + (int)data.AsPool().Count();
            return Math.Max(0, _limit - used);
        }
    }
}
