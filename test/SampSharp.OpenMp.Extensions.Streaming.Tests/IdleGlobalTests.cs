using System.Numerics;

namespace SampSharp.Entities.Extensions.Streaming.Tests;

// A refresh keeps what was collected for a player, which must not differ from collecting it again.
public class IdleGlobalTests
{
    private readonly IEntityManager _entities = TestWorld.CreateEntityManager();

    [Theory]
    [InlineData(1, 1000)]
    [InlineData(2, 5)]
    public void RefreshPlayer_should_stream_the_same_items_as_updating(int seed, int max)
    {
        var options = new StreamingOptions { MaxStreamInsPerUpdate = 1000, IdleUpdateInterval = TimeSpan.FromDays(1) };
        var updated = new TestGlobalLayer(options) { Max = max };
        var refreshed = new TestGlobalLayer(options) { Max = max };
        TestPlayer[] players = [_entities.AddPlayer(), _entities.AddPlayer()];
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
            var player = players[random.Next(players.Length)];

            switch (items.Count < 30 ? 0 : random.Next(16))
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
                    var enabled = !pair.Updated.IsEnabled;
                    Change(pair, x => x.IsEnabled = enabled);
                    break;
                case 6:
                    Change(pair, x => x.HideFor(player));
                    break;
                case 7:
                    Change(pair, x => x.ShowForAll());
                    break;
                case 8:
                    player.Position = position / 2;
                    break;
                case 9:
                    player.VirtualWorld = random.Next(2);
                    break;
            }

            foreach (var x in players)
            {
                updated.UpdatePlayer(x, StreamObserver.FromPlayer(x));
                refreshed.RefreshPlayer(x, StreamObserver.FromPlayer(x));
            }

            updated.Update();
            refreshed.Update();

            items.Where(x => refreshed.Streamed.Contains(x.Refreshed)).Select(x => items.IndexOf(x))
                .ShouldBe(items.Where(x => updated.Streamed.Contains(x.Updated)).Select(x => items.IndexOf(x)), $"round {round}");
        }
    }

    [Fact]
    public void RefreshPlayer_should_ask_a_filter_every_time()
    {
        var layer = new TestGlobalLayer(new StreamingOptions());
        var player = _entities.AddPlayer();
        var allowed = false;
        layer.Add(_entities, 0).Filter = _ => allowed;
        layer.RefreshPlayer(player, StreamObserver.FromPlayer(player));
        layer.Update();

        allowed = true;
        layer.RefreshPlayer(player, StreamObserver.FromPlayer(player));
        layer.Update();

        layer.Streamed.Count.ShouldBe(1);
    }
}
