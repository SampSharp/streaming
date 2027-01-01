using System.Numerics;
using SampSharp.Entities.SAMP;

namespace SampSharp.Entities.Extensions.Streaming.Tests;

// A refresh skips players for which nothing changed, which must not differ from updating them.
public class IdlePlayerTests
{
    private readonly IEntityManager _entities = TestWorld.CreateEntityManager();

    [Theory]
    [InlineData(1, 1, 100)]
    [InlineData(2, 5, 2)]
    [InlineData(3, 20, 100)]
    [InlineData(4, 1000, 3)]
    public void RefreshPlayer_should_stream_the_same_items_as_updating(int seed, int max, int streamIns)
    {
        // Never due for an update of its own, so only changes cause one.
        var options = new StreamingOptions { MaxStreamInsPerUpdate = streamIns, IdleUpdateInterval = TimeSpan.FromDays(1) };
        var updated = new TestPlayerLayer(options) { Max = max };
        var refreshed = new TestPlayerLayer(options) { Max = max };
        var player = _entities.AddPlayer();
        var items = new List<(TestItem Updated, TestItem Refreshed)>();
        var random = new Random(seed);

        float Distance() => random.Next(10) == 0 ? 3000 : (random.NextSingle() * 250) + 10;
        Vector3 Point() => new((random.NextSingle() * 1200) - 600, (random.NextSingle() * 1200) - 600, 0);

        void Change((TestItem Updated, TestItem Refreshed) pair, Action<TestItem> change)
        {
            change(pair.Updated);
            change(pair.Refreshed);
        }

        for (var round = 0; round < 1500; round++)
        {
            var pair = items.Count > 0 ? items[random.Next(items.Count)] : default;
            var position = Point();
            var distance = Distance();

            switch (items.Count < 30 ? 0 : random.Next(20))
            {
                case 0:
                    var added = (updated.Add(_entities, 0, distance), refreshed.Add(_entities, 0, distance));
                    Change(added, x => x.Position = position);
                    items.Add(added);
                    break;
                case 1:
                    items.Remove(pair);
                    Change(pair, x => _entities.Destroy(x.Entity));
                    break;
                case 2:
                    Change(pair, x => x.Position = position);
                    break;
                case 3:
                    Change(pair, x => x.StreamDistance = distance);
                    break;
                case 4:
                    var priority = random.Next(3);
                    Change(pair, x => x.Priority = priority);
                    break;
                case 5:
                    var world = random.Next(-1, 2);
                    Change(pair, x => x.VirtualWorld = world);
                    break;
                case 6:
                    var interior = random.Next(-1, 2);
                    Change(pair, x => x.Interior = interior);
                    break;
                case 7:
                    var enabled = !pair.Updated.IsEnabled;
                    Change(pair, x => x.IsEnabled = enabled);
                    break;
                case 8:
                    var visible = !pair.Updated.IsVisibleTo(player);
                    Change(pair, x =>
                    {
                        if (visible)
                        {
                            x.ShowFor(player);
                        }
                        else
                        {
                            x.HideFor(player);
                        }
                    });
                    break;
                case 9:
                    Change(pair, x => x.HideForAll());
                    break;
                case 10:
                    Change(pair, x => x.ShowForAll());
                    break;
                case 11:
                    player.Position = position / 2;
                    break;
                case 12:
                    player.VirtualWorld = random.Next(2);
                    break;
                case 13:
                    player.Interior = random.Next(2);
                    break;
            }

            var observer = StreamObserver.FromPlayer(player);
            updated.UpdatePlayer(player, observer);
            refreshed.RefreshPlayer(player, observer);

            items.Where(x => refreshed.IsStreamedIn(player, x.Refreshed)).Select(x => items.IndexOf(x))
                .ShouldBe(items.Where(x => updated.IsStreamedIn(player, x.Updated)).Select(x => items.IndexOf(x)), $"round {round}");
        }
    }

    [Fact]
    public void RefreshPlayer_should_skip_until_the_idle_interval_has_passed()
    {
        // Nothing tells the layer about the free slots, so only a full update sees them.
        var layer = new TestPlayerLayer(new StreamingOptions { IdleUpdateInterval = TimeSpan.FromSeconds(1) });
        var player = _entities.AddPlayer();
        layer.Add(_entities, 0);
        Refresh(layer, player);
        layer.Max = 0;
        Refresh(layer, player);
        layer.Log.ShouldBe(["in 0", "out 0"]);

        layer.Max = 10;
        Refresh(layer, player);
        layer.Log.ShouldBe(["in 0", "out 0", "in 0"]);
    }

    [Fact]
    public void RefreshPlayer_should_ask_a_filter_every_time()
    {
        var layer = new TestPlayerLayer(new StreamingOptions());
        var player = _entities.AddPlayer();
        var allowed = false;
        layer.Add(_entities, 0).Filter = _ => allowed;
        Refresh(layer, player);

        allowed = true;
        Refresh(layer, player);

        layer.Log.ShouldBe(["in 0"]);
    }

    [Fact]
    public void RefreshPlayer_should_wait_for_RefreshFilter_when_the_filter_is_not_polled()
    {
        var layer = new TestPlayerLayer(new StreamingOptions());
        var player = _entities.AddPlayer();
        var allowed = false;
        var item = layer.Add(_entities, 0);
        item.Filter = _ => allowed;
        item.IsFilterPolled = false;
        Refresh(layer, player);

        allowed = true;
        Refresh(layer, player);
        layer.Log.ShouldBeEmpty();

        item.RefreshFilter();
        Refresh(layer, player);
        layer.Log.ShouldBe(["in 0"]);
    }

    [Fact]
    public void RefreshPlayer_should_try_again_when_something_could_not_be_streamed_in()
    {
        var layer = new TestPlayerLayer(new StreamingOptions()) { FreeSlots = 0 };
        var player = _entities.AddPlayer();
        layer.Add(_entities, 0);
        Refresh(layer, player);

        layer.FreeSlots = 1;
        Refresh(layer, player);

        layer.Log.ShouldBe(["in 0"]);
    }

    private static void Refresh(TestPlayerLayer layer, Player player)
    {
        layer.RefreshPlayer(player, StreamObserver.FromPlayer(player));
    }
}
