using System.Numerics;
using SampSharp.Entities.SAMP;

namespace SampSharp.Entities.Extensions.Streaming;

/// <summary>
/// Creates dynamic 3D text labels.
/// </summary>
/// <remarks>
/// Events: <c>OnDynamicStreamIn</c> and <c>OnDynamicStreamOut</c> with a <see cref="DynamicTextLabel" /> and a
/// <see cref="Player" />.
/// </remarks>
public interface IDynamicTextLabelService
{
    /// <summary>
    /// Creates a dynamic 3D text label. The stream distance is the draw distance unless given.
    /// </summary>
    DynamicTextLabel CreateTextLabel(string text, Color color, Vector3 position, float drawDistance, float? streamDistance = null,
        bool testLos = true, int virtualWorld = -1, int interior = -1, EntityId parent = default);

    /// <summary>
    /// Gets the label which represents a dynamic label for a player, or <see langword="null" />.
    /// </summary>
    PlayerTextLabel? GetPlayerTextLabel(Player player, DynamicTextLabel textLabel);

    /// <summary>
    /// Gets the maximum number of labels which are streamed in for a player.
    /// </summary>
    int GetMaxStreamed(Player player);

    /// <summary>
    /// Overrides the maximum number of labels for a player until the player disconnects; <see langword="null" /> restores
    /// the default.
    /// </summary>
    void SetMaxStreamed(Player player, int? max);
}
