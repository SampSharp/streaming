using System.Numerics;
using SampSharp.Entities.SAMP;

namespace SampSharp.Entities.Extensions.Streaming;

/// <summary>
/// Creates dynamic map icons.
/// </summary>
/// <remarks>
/// Events: <c>OnDynamicStreamIn</c> and <c>OnDynamicStreamOut</c> with a <see cref="DynamicMapIcon" /> and a
/// <see cref="Player" />.
/// </remarks>
public interface IDynamicMapIconService
{
    /// <summary>
    /// Creates a dynamic map icon.
    /// </summary>
    DynamicMapIcon CreateMapIcon(Vector3 position, MapIcon icon, Color color = default, MapIconType style = MapIconType.Local,
        float? streamDistance = null, int virtualWorld = -1, int interior = -1, EntityId parent = default);

    /// <summary>
    /// Gets the maximum number of icons which are streamed in for a player.
    /// </summary>
    int GetMaxStreamed(Player player);

    /// <summary>
    /// Overrides the maximum number of icons for a player until the player disconnects; <see langword="null" /> restores
    /// the default.
    /// </summary>
    void SetMaxStreamed(Player player, int? max);
}
