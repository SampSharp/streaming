namespace SampSharp.Entities.SAMP.Streaming;

/// <summary>
/// Streams one type of item. The layers registered in the services are driven by the streaming system.
/// </summary>
public interface IStreamLayer
{
    /// <summary>
    /// Updates what is streamed for a player.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="observer">The state of the player.</param>
    void UpdatePlayer(Player player, in StreamObserver observer);

    /// <summary>
    /// Removes everything which is kept for a player.
    /// </summary>
    /// <param name="player">The player.</param>
    void RemovePlayer(Player player);

    /// <summary>
    /// Drops what the items keep about a player which left the server, such as whether it may see them. Called after
    /// <see cref="RemovePlayer" />.
    /// </summary>
    /// <param name="player">The player.</param>
    void ForgetPlayer(Player player);

    /// <summary>
    /// Called once per update interval, after the players have been updated.
    /// </summary>
    void Update();
}
