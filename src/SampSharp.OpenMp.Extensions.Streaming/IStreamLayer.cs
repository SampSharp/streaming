using SampSharp.Entities.SAMP;

namespace SampSharp.Entities.Extensions.Streaming;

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
    /// Updates a player in its turn of the update interval. A layer may skip a player for which nothing changed.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="observer">The state of the player.</param>
    void RefreshPlayer(Player player, in StreamObserver observer)
    {
        UpdatePlayer(player, observer);
    }

    /// <summary>
    /// Called every server tick. When it returns <see langword="true" />, <see cref="UpdateImmediately" /> is called
    /// for every player, followed by <see cref="FinishImmediateUpdates" />, so these items do not wait for the update interval.
    /// </summary>
    /// <returns>Whether items were added or their visibility changed since the previous call.</returns>
    bool StartImmediateUpdates()
    {
        return false;
    }

    /// <summary>
    /// Updates a player if it is near one of those items.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="observer">The state of the player.</param>
    void UpdateImmediately(Player player, in StreamObserver observer)
    {
    }

    /// <summary>
    /// Called after the players have been updated for those items.
    /// </summary>
    void FinishImmediateUpdates()
    {
    }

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
