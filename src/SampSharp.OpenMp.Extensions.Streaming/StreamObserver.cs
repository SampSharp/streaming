using System.Numerics;
using SampSharp.Entities.SAMP;

namespace SampSharp.Entities.Extensions.Streaming;

/// <summary>
/// A snapshot of the state of a player which decides what is streamed in.
/// </summary>
/// <param name="Position">The position of the player.</param>
/// <param name="ViewPosition">The position from which the player sees the world.</param>
/// <param name="VirtualWorld">The virtual world of the player.</param>
/// <param name="Interior">The interior of the player.</param>
/// <param name="LookAhead">The offset from the view position to where the player is expected to be shortly.</param>
public readonly record struct StreamObserver(Vector3 Position, Vector3 ViewPosition, int VirtualWorld, int Interior,
    Vector3 LookAhead = default)
{
    // A velocity of 1 in the game is 50 units per second.
    private const float VelocityUnit = 50;

    // The velocity is sent by the client, so it is not trusted.
    private const float MaxLookAhead = 150;

    /// <summary>
    /// Takes a snapshot of a player.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="lookAhead">How far ahead in time the position of the player is predicted.</param>
    public static StreamObserver FromPlayer(Player player, TimeSpan lookAhead = default)
    {
        ArgumentNullException.ThrowIfNull(player);

        var position = player.Position;
        var spectating = player.State == PlayerState.Spectating;
        var view = spectating ? player.CameraPosition : position;

        var offset = Vector3.Zero;
        if (!spectating && lookAhead > TimeSpan.Zero)
        {
            var velocity = player.Vehicle?.Velocity ?? player.Velocity;
            offset = velocity * (VelocityUnit * (float)lookAhead.TotalSeconds);

            var length = offset.Length();
            if (!float.IsFinite(length))
            {
                offset = Vector3.Zero;
            }
            else if (length > MaxLookAhead)
            {
                offset *= MaxLookAhead / length;
            }
        }

        return new StreamObserver(position, view, player.VirtualWorld, player.Interior, offset);
    }

    // Whether nothing which decides what is streamed in differs more than the tolerance.
    internal bool IsCloseTo(in StreamObserver other, float tolerance)
    {
        var max = tolerance * tolerance;
        return VirtualWorld == other.VirtualWorld && Interior == other.Interior &&
               Vector3.DistanceSquared(Position, other.Position) <= max &&
               Vector3.DistanceSquared(ViewPosition, other.ViewPosition) <= max &&
               Vector3.DistanceSquared(LookAhead, other.LookAhead) <= max;
    }

    /// <summary>
    /// Gets the distance from a point to the view position or the expected position, whichever is nearest.
    /// </summary>
    /// <param name="point">The point.</param>
    public float DistanceTo(Vector3 point)
    {
        var distance = Vector3.Distance(ViewPosition, point);
        return LookAhead == Vector3.Zero ? distance : Math.Min(distance, Vector3.Distance(ViewPosition + LookAhead, point));
    }
}
