using System.Numerics;

namespace SampSharp.Entities.SAMP.Streaming;

/// <summary>
/// A snapshot of the state of a player which decides what is streamed in.
/// </summary>
/// <param name="Position">The position of the player.</param>
/// <param name="ViewPosition">The position from which the player sees the world.</param>
/// <param name="VirtualWorld">The virtual world of the player.</param>
/// <param name="Interior">The interior of the player.</param>
public readonly record struct StreamObserver(Vector3 Position, Vector3 ViewPosition, int VirtualWorld, int Interior)
{
    /// <summary>
    /// Takes a snapshot of a player.
    /// </summary>
    /// <param name="player">The player.</param>
    public static StreamObserver FromPlayer(Player player)
    {
        ArgumentNullException.ThrowIfNull(player);

        var position = player.Position;
        var view = player.State == PlayerState.Spectating ? player.CameraPosition : position;

        return new StreamObserver(position, view, player.VirtualWorld, player.Interior);
    }
}
