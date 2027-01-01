using System.Numerics;
using SampSharp.Entities.SAMP;

namespace SampSharp.Entities.Extensions.Streaming;

/// <summary>
/// Creates dynamic checkpoints and race checkpoints. Do not set checkpoints of players yourself while using these, as
/// a player has only one of each.
/// </summary>
/// <remarks>
/// Events: <c>OnPlayerEnterDynamicCheckpoint(Player, DynamicCheckpoint)</c>,
/// <c>OnPlayerLeaveDynamicCheckpoint(Player, DynamicCheckpoint)</c>,
/// <c>OnPlayerEnterDynamicRaceCheckpoint(Player, DynamicRaceCheckpoint)</c>,
/// <c>OnPlayerLeaveDynamicRaceCheckpoint(Player, DynamicRaceCheckpoint)</c>, and <c>OnDynamicStreamIn</c> and
/// <c>OnDynamicStreamOut</c>.
/// </remarks>
public interface IDynamicCheckpointService
{
    /// <summary>
    /// Creates a dynamic checkpoint.
    /// </summary>
    DynamicCheckpoint CreateCheckpoint(Vector3 position, float size, float? streamDistance = null, int virtualWorld = -1,
        int interior = -1, EntityId parent = default);

    /// <summary>
    /// Creates a dynamic race checkpoint.
    /// </summary>
    DynamicRaceCheckpoint CreateRaceCheckpoint(CheckpointType type, Vector3 position, Vector3 nextPosition, float size,
        float? streamDistance = null, int virtualWorld = -1, int interior = -1, EntityId parent = default);

    /// <summary>
    /// Gets the dynamic checkpoint which a player has, or <see langword="null" />.
    /// </summary>
    DynamicCheckpoint? GetCheckpoint(Player player);

    /// <summary>
    /// Gets the dynamic race checkpoint which a player has, or <see langword="null" />.
    /// </summary>
    DynamicRaceCheckpoint? GetRaceCheckpoint(Player player);
}
