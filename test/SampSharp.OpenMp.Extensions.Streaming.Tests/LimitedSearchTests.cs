using System.Numerics;

namespace SampSharp.Entities.Extensions.Streaming.Tests;

// The search stops early when there is a limit, so compare what it selects with looking at every item.
public class LimitedSearchTests
{
    [Theory]
    [InlineData(1, 1)]
    [InlineData(2, 7)]
    [InlineData(3, 40)]
    [InlineData(4, 1000)]
    public void A_layer_should_stream_the_same_items_as_looking_at_all_of_them(int seed, int max)
    {
        const float margin = 10;
        var entities = TestWorld.CreateEntityManager();
        var random = new Random(seed);
        var layer = new TestPlayerLayer(new StreamingOptions { StreamOutMargin = margin, MaxStreamInsPerUpdate = int.MaxValue })
        {
            Max = max
        };
        var player = entities.AddPlayer();
        var items = new List<TestItem>();
        var streamed = new HashSet<TestItem>();

        float Distance() => random.Next(10) == 0 ? 3000 : (random.NextSingle() * 250) + 10;
        Vector3 Point() => new((random.NextSingle() * 1200) - 600, (random.NextSingle() * 1200) - 600, random.NextSingle() * 20);

        for (var round = 0; round < 150; round++)
        {
            for (var i = 0; i < 20; i++)
            {
                switch (items.Count < 50 ? 0 : random.Next(6))
                {
                    case 0:
                    case 1:
                        var added = layer.Add(entities, 0, Distance());
                        added.Position = Point();
                        added.Priority = random.Next(3);
                        items.Add(added);
                        break;
                    case 2:
                        var removed = items[random.Next(items.Count)];
                        items.Remove(removed);
                        streamed.Remove(removed);
                        entities.Destroy(removed.Entity);
                        break;
                    case 3:
                        items[random.Next(items.Count)].Position = Point();
                        break;
                    case 4:
                        items[random.Next(items.Count)].StreamDistance = Distance();
                        break;
                    default:
                        items[random.Next(items.Count)].Priority = random.Next(3);
                        break;
                }
            }

            player.Position = Point() / 2;
            layer.UpdatePlayer(player, StreamObserver.FromPlayer(player));

            var expected = items
                .Select(item => (Item: item, Distance: Vector3.Distance(player.Position, item.Position), In: streamed.Contains(item)))
                .Where(x => x.Distance <= x.Item.StreamDistance + (x.In ? margin : 0))
                .OrderByDescending(x => x.Item.Priority)
                .ThenBy(x => x.In ? Math.Max(0, x.Distance - margin) : x.Distance)
                .Take(max)
                .ToList();

            var actual = items.Where(x => layer.IsStreamedIn(player, x)).ToList();

            // Items which are equally good are interchangeable.
            (double, double) Key(TestItem x) => (x.Priority, Math.Max(0,
                Vector3.Distance(player.Position, x.Position) - (streamed.Contains(x) ? margin : 0)));
            actual.Select(Key).Order().ShouldBe(expected.Select(x => Key(x.Item)).Order(), $"round {round}");

            streamed = actual.ToHashSet();
        }
    }
}
