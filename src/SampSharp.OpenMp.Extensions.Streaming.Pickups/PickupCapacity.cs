using SampSharp.OpenMp.Core.Api;

namespace SampSharp.Entities.Extensions.Streaming;

internal interface IPickupCapacity
{
    int FreeSlots { get; }
}

// open.mp returns nothing when the pool is full, so the room has to be checked before a pickup is created.
internal sealed class PickupCapacity(SampSharpEnvironment environment) : IPickupCapacity
{
    private const int Limit = 4096;

    private readonly IPickupsComponent _pickups = environment.Components.QueryComponent<IPickupsComponent>();

    public int FreeSlots
    {
        get
        {
            unsafe
            {
                return Math.Max(0, Limit - (int)_pickups.AsPool().Count());
            }
        }
    }
}
