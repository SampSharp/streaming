using SampSharp.Entities.SAMP;
using SampSharp.OpenMp.Core.Api;

namespace SampSharp.Entities.Extensions.Streaming;

internal interface ITextLabelCapacity
{
    int GetFreeSlots(Player player);
}

// open.mp returns nothing when the pool is full, so the room has to be checked before a label is created.
internal sealed class TextLabelCapacity : ITextLabelCapacity
{
    private const int Limit = 1024;

    public int GetFreeSlots(Player player)
    {
        unsafe
        {
            IPlayer native = player;
            return native.TryQueryExtension<IPlayerTextLabelData>(out var data)
                ? Math.Max(0, Limit - (int)data.AsPool().Count())
                : 0;
        }
    }
}
