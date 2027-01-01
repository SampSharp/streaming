using System.Numerics;
using BenchmarkDotNet.Attributes;
using Microsoft.Extensions.Options;
using Moq;
using SampSharp.Entities;
using SampSharp.Entities.SAMP;
using SampSharp.Entities.Extensions.Streaming;
using SampSharp.Entities.Extensions.Streaming.Tests;

/// <summary>
/// One update of the pickups with all players.
/// </summary>
[InProcess]
[MemoryDiagnoser]
public class PickupBenchmarks
{
    private DynamicPickupStreamer _streamer = null!;
    private Player[] _players = null!;
    private StreamObserver[] _observers = null!;

    [Params(50, 500)]
    public int Players { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        var entities = TestWorld.CreateEntityManager();
        var random = new Random(1);
        Vector3 Point() => new((random.NextSingle() * 3000) - 1500, (random.NextSingle() * 3000) - 1500, 0);

        var world = new Mock<IWorldService>();
        world.Setup(x => x.CreatePickup(It.IsAny<int>(), It.IsAny<PickupType>(), It.IsAny<Vector3>(), It.IsAny<int>(),
            It.IsAny<EntityId>())).Returns(() =>
        {
            var pickup = new FakePickup();
            entities.AddComponent(EntityId.NewEntityId(), pickup);
            return pickup;
        });

        _streamer = new DynamicPickupStreamer(entities, world.Object, new FakeEventDispatcher(),
            Options.Create(new StreamingOptions()), Options.Create(new DynamicPickupOptions()), new Capacity());

        for (var i = 0; i < 2_000; i++)
        {
            _streamer.CreatePickup(1274, PickupType.ShowTillPickedUp, Point());
        }

        _players = Enumerable.Range(0, Players).Select(_ => (Player)entities.AddPlayer(Point())).ToArray();
        _observers = _players.Select(x => StreamObserver.FromPlayer(x)).ToArray();

        // Creations per update are limited, so it takes a while before everything is there.
        for (var i = 0; i < 30; i++)
        {
            Update();
        }
    }

    [Benchmark]
    public void Update()
    {
        for (var i = 0; i < _players.Length; i++)
        {
            _streamer.UpdatePlayer(_players[i], _observers[i]);
        }

        _streamer.Update();
    }

    // Every player stands still and nothing changes.
    [Benchmark]
    public void Refresh()
    {
        for (var i = 0; i < _players.Length; i++)
        {
            _streamer.RefreshPlayer(_players[i], _observers[i]);
        }

        _streamer.Update();
    }

    private sealed class Capacity : IPickupCapacity
    {
        public int FreeSlots => int.MaxValue;
    }

    private sealed class FakePickup() : Pickup(default, default)
    {
        public override Vector3 Position { get; set; }
        public override int VirtualWorld { get; set; }

        public override void SetHiddenForPlayer(Player player, bool hidden)
        {
        }
    }
}
