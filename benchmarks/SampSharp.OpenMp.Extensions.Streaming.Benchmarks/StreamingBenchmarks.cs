using System.Numerics;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Running;
using SampSharp.Entities;
using SampSharp.Entities.SAMP;
using SampSharp.Entities.Extensions.Streaming;
using SampSharp.Entities.Extensions.Streaming.Tests;

BenchmarkSwitcher.FromAssembly(typeof(StreamingBenchmarks).Assembly).Run(args);

/// <summary>
/// One update of all players, with the items spread over a square of 3000 by 3000 around the centre of the map.
/// </summary>
[InProcess]
[MemoryDiagnoser]
public class StreamingBenchmarks
{
    private Item[] _changed = null!;
    private IEntityManager _entities = null!;
    private Item _moving = null!;
    private PlayerLayer _playerLayer = null!;
    private GlobalLayer _globalLayer = null!;
    private Player[] _players = null!;
    private StreamObserver[] _observers = null!;

    [Params(2_000, 20_000)]
    public int Items { get; set; }

    [Params(50, 500)]
    public int Players { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        var entities = _entities = TestWorld.CreateEntityManager();
        var random = new Random(1);
        Vector3 Point() => new((random.NextSingle() * 3000) - 1500, (random.NextSingle() * 3000) - 1500, 0);

        _playerLayer = new PlayerLayer(new StreamingOptions());
        _globalLayer = new GlobalLayer(new StreamingOptions());

        for (var i = 0; i < Items; i++)
        {
            var position = Point();
            foreach (var index in new[] { _playerLayer.Items, _globalLayer.Items })
            {
                var item = new Item(position, 200);
                entities.AddComponent(EntityId.NewEntityId(), item);
                index.Add(item);
            }
        }

        _changed = _playerLayer.Items.Items.Take(100).ToArray();
        _moving = _playerLayer.Items.Items.Last();
        _players = Enumerable.Range(0, Players).Select(_ => (Player)entities.AddPlayer(Point())).ToArray();
        _observers = _players.Select(x => StreamObserver.FromPlayer(x)).ToArray();

        // Everything in range is streamed in, so the benchmarks measure the updates after that.
        for (var i = 0; i < 10; i++)
        {
            PlayerUpdate();
            GlobalUpdate();
        }
    }

    [Benchmark]
    public void PlayerUpdate()
    {
        for (var i = 0; i < _players.Length; i++)
        {
            _playerLayer.UpdatePlayer(_players[i], _observers[i]);
        }
    }

    // Every player stands still and nothing changes.
    [Benchmark]
    public void PlayerRefreshIdle()
    {
        for (var i = 0; i < _players.Length; i++)
        {
            _playerLayer.RefreshPlayer(_players[i], _observers[i]);
        }
    }

    // Every player stands still while one item moves.
    [Benchmark]
    public void PlayerRefreshWithMovingItem()
    {
        _moving.Position = _moving.Position with { X = -_moving.Position.X };
        PlayerRefreshIdle();
    }

    // One item is added near the centre, so the players around it are updated right away. It is destroyed again.
    [Benchmark]
    public void PlayerAddedItem()
    {
        var item = new Item(Vector3.Zero, 200);
        _entities.AddComponent(EntityId.NewEntityId(), item);
        _playerLayer.Items.Add(item);

        _playerLayer.StartImmediateUpdates();
        for (var i = 0; i < _players.Length; i++)
        {
            _playerLayer.UpdateImmediately(_players[i], _observers[i]);
        }

        _entities.Destroy(item.Entity);
    }

    [Benchmark]
    public void GlobalUpdate()
    {
        for (var i = 0; i < _players.Length; i++)
        {
            _globalLayer.UpdatePlayer(_players[i], _observers[i]);
        }

        _globalLayer.Update();
    }

    // What is left for one tick: the players are collected over the ticks before it.
    [Benchmark]
    public void GlobalApply()
    {
        _globalLayer.Update();
    }

    [Benchmark]
    public void Change100Items()
    {
        foreach (var item in _changed)
        {
            item.Touch();
        }
    }

    private sealed class Item(Vector3 position, float streamDistance) : StreamedComponent(position, streamDistance)
    {
        public void Touch() => NotifyChanged(StreamedProperty.Appearance);
    }

    private sealed class PlayerLayer(StreamingOptions options)
        : PlayerStreamLayer<Item, object>(options, new FakeEventDispatcher())
    {
        public StreamIndex<Item> Items => Index;

        protected override int MaxStreamed => 500;

        protected override object StreamIn(Player player, Item item) => item;

        protected override void StreamOut(Player player, Item item, object handle)
        {
        }

        protected override void OnStreamedIn(Player player, Item item)
        {
        }

        protected override void OnItemChanged(Item item, StreamedProperty property)
        {
            foreach (var viewer in GetViewers(item).ToArray())
            {
                GC.KeepAlive(viewer.Handle);
            }
        }
    }

    private sealed class GlobalLayer(StreamingOptions options)
        : GlobalStreamLayer<Item, object>(options, new FakeEventDispatcher())
    {
        public StreamIndex<Item> Items => Index;

        protected override int MaxStreamed => 500;

        protected override object StreamIn(Item item) => item;

        protected override void StreamOut(Item item, object handle)
        {
        }
    }
}
