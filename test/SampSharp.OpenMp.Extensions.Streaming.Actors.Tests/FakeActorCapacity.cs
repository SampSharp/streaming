namespace SampSharp.Entities.SAMP.Streaming.Tests;

internal sealed class FakeActorCapacity : IActorCapacity
{
    public int FreeSlots { get; set; } = int.MaxValue;
}
