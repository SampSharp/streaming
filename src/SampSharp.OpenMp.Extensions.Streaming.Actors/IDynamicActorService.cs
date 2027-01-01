using System.Numerics;
using SampSharp.Entities.SAMP;

namespace SampSharp.Entities.Extensions.Streaming;

/// <summary>
/// Creates dynamic actors. Destroy an actor with <see cref="Component.Destroy" /> or by destroying its entity.
/// </summary>
/// <remarks>
/// Events: <c>OnPlayerGiveDamageDynamicActor(Player, DynamicActor, float, uint, BodyPart)</c>, and
/// <c>OnDynamicStreamIn</c> and <c>OnDynamicStreamOut</c> with a <see cref="DynamicActor" /> and a <see cref="Player" />.
/// </remarks>
public interface IDynamicActorService
{
    /// <summary>
    /// Creates a dynamic actor.
    /// </summary>
    /// <param name="skin">The skin.</param>
    /// <param name="position">The position.</param>
    /// <param name="angle">The facing angle in degrees.</param>
    /// <param name="streamDistance">The stream distance, or <see langword="null" /> for the default.</param>
    /// <param name="virtualWorld">The virtual world.</param>
    /// <param name="interior">The interior of players who see the actor, or -1 for every interior.</param>
    /// <param name="parent">The parent of the entity.</param>
    DynamicActor CreateActor(int skin, Vector3 position, float angle, float? streamDistance = null, int virtualWorld = 0,
        int interior = -1, EntityId parent = default);

    /// <summary>
    /// Gets the actor which currently represents a dynamic actor, or <see langword="null" /> if no player is near it.
    /// </summary>
    Actor? GetActor(DynamicActor dynamicActor);

    /// <summary>
    /// Gets the dynamic actor which an actor represents, such as <c>Player.TargetActor</c>, or <see langword="null" />.
    /// </summary>
    DynamicActor? GetDynamicActor(Actor actor);
}
