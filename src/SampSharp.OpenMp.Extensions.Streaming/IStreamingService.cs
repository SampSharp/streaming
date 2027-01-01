using SampSharp.Entities.SAMP;

namespace SampSharp.Entities.Extensions.Streaming;

/// <summary>
/// Provides control over the streaming of items.
/// </summary>
public interface IStreamingService
{
    /// <summary>
    /// Updates what is streamed for a player immediately, for example after teleporting the player. Items which exist
    /// once for all players, such as actors, follow at the next update interval.
    /// </summary>
    /// <param name="player">The player.</param>
    void Update(Player player);
}
