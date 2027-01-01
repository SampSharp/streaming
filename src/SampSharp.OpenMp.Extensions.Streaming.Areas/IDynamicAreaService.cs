using System.Numerics;
using SampSharp.Entities.SAMP;

namespace SampSharp.Entities.Extensions.Streaming;

/// <summary>
/// Creates dynamic areas. Destroy an area with <see cref="Component.Destroy" /> or by destroying its entity; this does
/// not raise a leave event, and neither does a player disconnecting.
/// </summary>
/// <remarks>
/// Events: <c>OnPlayerEnterDynamicArea(Player, DynamicArea)</c> and <c>OnPlayerLeaveDynamicArea(Player, DynamicArea)</c>.
/// Players are checked every update interval, so a fast player can cross a small area without an event.
/// </remarks>
public interface IDynamicAreaService
{
    /// <summary>Creates a circle.</summary>
    DynamicCircle CreateCircle(Vector2 center, float radius, int virtualWorld = -1, int interior = -1, EntityId parent = default);

    /// <summary>Creates a sphere.</summary>
    DynamicSphere CreateSphere(Vector3 center, float radius, int virtualWorld = -1, int interior = -1, EntityId parent = default);

    /// <summary>Creates a cylinder.</summary>
    DynamicCylinder CreateCylinder(Vector2 center, float radius, float minZ, float maxZ, int virtualWorld = -1, int interior = -1,
        EntityId parent = default);

    /// <summary>Creates a rectangle.</summary>
    DynamicRectangle CreateRectangle(Vector2 min, Vector2 max, int virtualWorld = -1, int interior = -1, EntityId parent = default);

    /// <summary>Creates a box.</summary>
    DynamicCuboid CreateCuboid(Vector3 min, Vector3 max, int virtualWorld = -1, int interior = -1, EntityId parent = default);

    /// <summary>Creates a polygon.</summary>
    DynamicPolygon CreatePolygon(IEnumerable<Vector2> points, float minZ = float.NegativeInfinity, float maxZ = float.PositiveInfinity,
        int virtualWorld = -1, int interior = -1, EntityId parent = default);

    /// <summary>Determines whether a player was inside an area at the last update.</summary>
    bool IsPlayerInArea(Player player, DynamicArea area);

    /// <summary>Gets the areas a player was inside at the last update.</summary>
    IReadOnlyCollection<DynamicArea> GetAreas(Player player);

    /// <summary>Gets the players which were inside an area at the last update.</summary>
    IReadOnlyCollection<Player> GetPlayers(DynamicArea area);
}
