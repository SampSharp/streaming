using Microsoft.Extensions.Options;
using SampSharp.Entities.SAMP;

namespace SampSharp.Entities.Extensions.Streaming;

internal sealed class StreamingSystem : ITickingSystem, IStreamingService
{
    private readonly IEntityManager _entityManager;
    private readonly IStreamLayer[] _layers;
    private readonly StreamingOptions _options;
    private readonly TimeProvider _timeProvider;
    private readonly List<IStreamLayer> _urgent = [];
    private long _cycleStart;
    private Player[]? _players;
    private int _next;

    public StreamingSystem(IEntityManager entityManager, IEnumerable<IStreamLayer> layers, IOptions<StreamingOptions> options,
        TimeProvider timeProvider)
    {
        _entityManager = entityManager;
        _layers = layers.ToArray();
        _options = options.Value;
        _timeProvider = timeProvider;
    }

    public void Tick()
    {
        if (_players is null)
        {
            StartCycle();
        }

        StreamUrgentItems();

        var progress = _options.UpdateInterval > TimeSpan.Zero
            ? _timeProvider.GetElapsedTime(_cycleStart) / _options.UpdateInterval
            : 1;

        var players = _players!;
        var target = progress >= 1 ? players.Length : (int)Math.Ceiling(progress * players.Length);

        while (_next < target)
        {
            Update(players[_next++], false);
        }

        if (progress >= 1)
        {
            foreach (var layer in _layers)
            {
                layer.Update();
            }

            StartCycle();
        }
    }

    public void Update(Player player)
    {
        ArgumentNullException.ThrowIfNull(player);
        Update(player, true);
    }

    private void Update(Player player, bool full)
    {

        // The player may have disconnected since the cycle started.
        if (!player.IsComponentAlive || player.IsDestroying)
        {
            return;
        }

        if (!CanStreamTo(player))
        {
            Remove(player);
            return;
        }

        var observer = StreamObserver.FromPlayer(player, _options.LookAhead);
        foreach (var layer in _layers)
        {
            if (full)
            {
                layer.UpdatePlayer(player, observer);
            }
            else
            {
                layer.RefreshPlayer(player, observer);
            }
        }
    }

    [Event]
    public void OnPlayerDisconnect(Player player, DisconnectReason reason)
    {
        Remove(player);

        foreach (var layer in _layers)
        {
            layer.ForgetPlayer(player);
        }

        // Don't update the player again in this cycle.
        if (_players is not null)
        {
            var index = Array.IndexOf(_players, player, _next);
            if (index >= 0)
            {
                (_players[index], _players[_next]) = (_players[_next], _players[index]);
                _next++;
            }
        }
    }

    [Event]
    public void OnPlayerInteriorChange(Player player, uint newInterior, uint oldInterior)
    {
        Update(player);
    }

    // New items and changes of visibility are applied right away, without waiting for the turn of each player.
    private void StreamUrgentItems()
    {
        _urgent.Clear();
        foreach (var layer in _layers)
        {
            if (layer.StartImmediateUpdates())
            {
                _urgent.Add(layer);
            }
        }

        if (_urgent.Count == 0)
        {
            return;
        }

        foreach (var player in _entityManager.GetComponents<Player>())
        {
            if (!player.IsComponentAlive || player.IsDestroying || !CanStreamTo(player))
            {
                continue;
            }

            var observer = StreamObserver.FromPlayer(player, _options.LookAhead);
            foreach (var layer in _urgent)
            {
                layer.UpdateImmediately(player, observer);
            }
        }

        foreach (var layer in _urgent)
        {
            layer.FinishImmediateUpdates();
        }
    }

    private static bool CanStreamTo(Player player)
    {
        return player.State != PlayerState.None && !player.IsNpc;
    }

    private void Remove(Player player)
    {
        foreach (var layer in _layers)
        {
            layer.RemovePlayer(player);
        }
    }

    private void StartCycle()
    {
        _players = _entityManager.GetComponents<Player>();
        _next = 0;
        _cycleStart = _timeProvider.GetTimestamp();
    }
}
