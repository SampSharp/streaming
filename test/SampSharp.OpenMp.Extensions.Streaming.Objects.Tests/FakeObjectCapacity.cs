namespace SampSharp.Entities.SAMP.Streaming.Tests;

internal sealed class FakeObjectCapacity : IObjectCapacity
{
    public int FreeSlots { get; set; } = int.MaxValue;

    public int GetFreeSlots(Player player) => FreeSlots;
}
