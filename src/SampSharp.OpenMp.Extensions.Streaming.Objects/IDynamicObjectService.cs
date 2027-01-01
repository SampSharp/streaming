using System.Numerics;
using SampSharp.Entities.SAMP;

namespace SampSharp.Entities.Extensions.Streaming;

/// <summary>
/// Creates dynamic objects. Destroy an object with <see cref="Component.Destroy" /> or by destroying its entity.
/// </summary>
/// <remarks>
/// Events: <c>OnDynamicObjectMoved(DynamicObject)</c>, and <c>OnDynamicStreamIn</c> and <c>OnDynamicStreamOut</c> with a
/// <see cref="DynamicObject" /> and a <see cref="Player" />.
/// </remarks>
public interface IDynamicObjectService
{
    /// <summary>
    /// Creates a dynamic object.
    /// </summary>
    /// <param name="modelId">The model ID.</param>
    /// <param name="position">The position.</param>
    /// <param name="rotation">The rotation in degrees.</param>
    /// <param name="streamDistance">The stream distance, or <see langword="null" /> for the default.</param>
    /// <param name="virtualWorld">The virtual world, or -1 for every virtual world.</param>
    /// <param name="interior">The interior, or -1 for every interior.</param>
    /// <param name="drawDistance">The draw distance, or 0 for the default of the model.</param>
    /// <param name="parent">The parent of the entity.</param>
    DynamicObject CreateObject(int modelId, Vector3 position, Vector3 rotation, float? streamDistance = null, int virtualWorld = -1,
        int interior = -1, float drawDistance = 0, EntityId parent = default);

    /// <summary>
    /// Determines whether an object is streamed in for a player.
    /// </summary>
    /// <summary>
    /// Gets the maximum number of objects which are streamed in for a player.
    /// </summary>
    int GetMaxStreamed(Player player);

    /// <summary>
    /// Overrides the maximum number of objects for a player until the player disconnects; <see langword="null" /> restores
    /// the default.
    /// </summary>
    void SetMaxStreamed(Player player, int? max);

    /// <summary>
    /// Determines whether an object is streamed in for a player.
    /// </summary>
    bool IsStreamedIn(Player player, DynamicObject dynamicObject);

    /// <summary>
    /// Gets the objects which are streamed in for a player.
    /// </summary>
    IReadOnlyCollection<DynamicObject> GetStreamedObjects(Player player);

    /// <summary>
    /// Gets the player object which represents a dynamic object for a player, or <see langword="null" /> if it is not
    /// streamed in. It is destroyed when the object streams out.
    /// </summary>
    PlayerObject? GetPlayerObject(Player player, DynamicObject dynamicObject);

    /// <summary>
    /// Gets the dynamic object which a player object of a player represents, such as the target of the camera of the
    /// player, or <see langword="null" />.
    /// </summary>
    DynamicObject? GetDynamicObject(Player player, PlayerObject playerObject);

    /// <summary>
    /// Lets a player edit an object. It stays streamed in while the player edits it. The result is raised as
    /// <c>OnPlayerEditDynamicObject(Player, DynamicObject, ObjectEditResponse, Vector3 position, Vector3 rotation)</c>
    /// and is not applied to the object by itself.
    /// </summary>
    /// <returns><see langword="false" /> if the object could not be streamed in for the player.</returns>
    bool Edit(Player player, DynamicObject dynamicObject);

    /// <summary>
    /// Stops the editing of a player.
    /// </summary>
    void CancelEdit(Player player);

    /// <summary>
    /// Attaches the camera of a player to an object, which stays streamed in until <see cref="DetachCamera" />. A player
    /// can either edit an object or watch one.
    /// </summary>
    /// <returns><see langword="false" /> if the object could not be streamed in for the player.</returns>
    bool AttachCamera(Player player, DynamicObject dynamicObject);

    /// <summary>
    /// Puts the camera of a player behind the player again.
    /// </summary>
    void DetachCamera(Player player);
}
