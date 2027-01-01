using SampSharp.Entities.SAMP;

namespace SampSharp.Entities.Extensions.Streaming.Tests;

internal sealed class FakeActorCapacity : IActorCapacity
{
    public int FreeSlots { get; set; } = int.MaxValue;
}

internal sealed class FakeActorNetwork : IActorNetwork
{
    public List<(Actor, Player)> StreamedOut { get; } = [];

    public void StreamOutFor(Actor actor, Player player)
    {
        StreamedOut.Add((actor, player));
    }
}
