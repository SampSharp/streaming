using SampSharp.OpenMp.Core.Api;

namespace SampSharp.Entities.Extensions.Streaming;

internal interface IActorCapacity
{
    int FreeSlots { get; }
}

// open.mp returns nothing when the pool is full, so the room has to be checked before an actor is created.
internal sealed class ActorCapacity(SampSharpEnvironment environment) : IActorCapacity
{
    private const int Limit = 1000;

    private readonly IActorsComponent _actors = environment.Components.QueryComponent<IActorsComponent>();

    public int FreeSlots
    {
        get
        {
            unsafe
            {
                return Math.Max(0, Limit - (int)_actors.AsPool().Count());
            }
        }
    }
}
