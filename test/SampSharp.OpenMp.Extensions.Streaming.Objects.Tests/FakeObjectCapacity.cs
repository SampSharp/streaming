using SampSharp.Entities.SAMP;

namespace SampSharp.Entities.Extensions.Streaming.Tests;

internal sealed class FakeObjectCapacity : IObjectCapacity
{
    public int FreeSlots { get; set; } = int.MaxValue;

    public int GetFreeSlots(Player player) => FreeSlots;
}
