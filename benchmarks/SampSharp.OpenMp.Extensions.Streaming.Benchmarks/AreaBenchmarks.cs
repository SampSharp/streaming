using System.Numerics;
using BenchmarkDotNet.Attributes;
using Microsoft.Extensions.Options;
using SampSharp.Entities;
using SampSharp.Entities.SAMP;
using SampSharp.Entities.Extensions.Streaming;
using SampSharp.Entities.Extensions.Streaming.Tests;

/// <summary>
/// The areas of all players: once the update of each interval, and once the check of one player update of each.
/// </summary>
[InProcess]
[MemoryDiagnoser]
public class AreaBenchmarks
{
    private DynamicAreaStreamer _streamer = null!;
    private Player[] _players = null!;
    private StreamObserver[] _observers = null!;

    [Params(1_000, 10_000)]
    public int Areas { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        var entities = TestWorld.CreateEntityManager();
        var random = new Random(1);
        Vector2 Point() => new((random.NextSingle() * 3000) - 1500, (random.NextSingle() * 3000) - 1500);

        _streamer = new DynamicAreaStreamer(entities, new FakeEventDispatcher(), Options.Create(new StreamingOptions()));
        for (var i = 0; i < Areas; i++)
        {
            _streamer.CreateCircle(Point(), 15);
        }

        _players = Enumerable.Range(0, 500).Select(_ => (Player)entities.AddPlayer(new Vector3(Point(), 0))).ToArray();
        _observers = _players.Select(x => StreamObserver.FromPlayer(x)).ToArray();
        Interval();
    }

    [Benchmark]
    public void Interval()
    {
        for (var i = 0; i < _players.Length; i++)
        {
            _streamer.UpdatePlayer(_players[i], _observers[i]);
        }
    }

    [Benchmark]
    public void PlayerUpdate()
    {
        foreach (var player in _players)
        {
            _streamer.CheckNearby(player);
        }
    }
}
