using System.Numerics;
using BenchmarkDotNet.Attributes;
using SampSharp.Entities;
using SampSharp.Entities.SAMP;
using SampSharp.Entities.Extensions.Streaming;
using SampSharp.Entities.Extensions.Streaming.Tests;

/// <summary>
/// One update of all players of a crowded map: far more items are in range than the limit allows.
/// </summary>
[InProcess]
[MemoryDiagnoser]
public class DenseBenchmarks
{
    private Layer _layer = null!;
    private Player[] _players = null!;
    private StreamObserver[] _observers = null!;

    [Params(50, 500)]
    public int Players { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        var entities = TestWorld.CreateEntityManager();
        var random = new Random(1);
        Vector3 Point() => new((random.NextSingle() * 1000) - 500, (random.NextSingle() * 1000) - 500, 0);

        _layer = new Layer(new StreamingOptions());

        for (var i = 0; i < 20_000; i++)
        {
            var item = new Item(Point(), 200);
            entities.AddComponent(EntityId.NewEntityId(), item);
            _layer.Items.Add(item);
        }

        _players = Enumerable.Range(0, Players).Select(_ => (Player)entities.AddPlayer(Point())).ToArray();
        _observers = _players.Select(x => StreamObserver.FromPlayer(x)).ToArray();

        for (var i = 0; i < 10; i++)
        {
            Update();
        }
    }

    [Benchmark]
    public void Update()
    {
        for (var i = 0; i < _players.Length; i++)
        {
            _layer.UpdatePlayer(_players[i], _observers[i]);
        }
    }

    private sealed class Item(Vector3 position, float streamDistance) : StreamedComponent(position, streamDistance);

    private sealed class Layer(StreamingOptions options) : PlayerStreamLayer<Item, object>(options, new FakeEventDispatcher())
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
    }
}
