using System.Numerics;
using SampSharp.Entities.SAMP;

namespace SampSharp.Entities.Extensions.Streaming;

/// <summary>
/// Creates dynamic pickups.
/// </summary>
/// <remarks>
/// Events: <c>OnPlayerPickUpDynamicPickup(Player, DynamicPickup)</c>, and <c>OnDynamicStreamIn</c> and
/// <c>OnDynamicStreamOut</c> with a <see cref="DynamicPickup" /> and a <see cref="Player" />.
/// </remarks>
public interface IDynamicPickupService
{
    /// <summary>
    /// Creates a dynamic pickup.
    /// </summary>
    DynamicPickup CreatePickup(int model, PickupType type, Vector3 position, float? streamDistance = null, int virtualWorld = -1,
        int interior = -1, EntityId parent = default);

    /// <summary>
    /// Gets the pickup which currently represents a dynamic pickup, or <see langword="null" /> if no player is near it.
    /// </summary>
    Pickup? GetPickup(DynamicPickup dynamicPickup);
}
