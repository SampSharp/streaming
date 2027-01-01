using System.Numerics;
using SampSharp.Entities.Extensions.Streaming.Spatial;

namespace SampSharp.Entities.Extensions.Streaming.Tests;

public class QuadtreeTests
{
    private static List<int> Query(Quadtree<int> tree, Vector2 point, float margin = 0)
    {
        var results = new List<int>();
        tree.Query(point, margin, results);
        results.Sort();
        return results;
    }

    [Fact]
    public void Query_should_include_boundary_and_margin()
    {
        var tree = new Quadtree<int>(100);
        tree.Insert(1, new Vector2(10, 0), 5);

        Query(tree, new Vector2(15, 0)).ShouldBe([1]);
        Query(tree, new Vector2(16, 0)).ShouldBeEmpty();
        Query(tree, new Vector2(16, 0), 1).ShouldBe([1]);
    }

    [Fact]
    public void Query_should_find_circles_outside_the_bounds_and_of_infinite_radius()
    {
        var tree = new Quadtree<int>(100);
        tree.Insert(1, new Vector2(5000, 5000), 10);
        tree.Insert(2, Vector2.Zero, float.PositiveInfinity);

        Query(tree, new Vector2(5001, 5000)).ShouldBe([1, 2]);
    }

    [Fact]
    public void Update_and_Remove_should_move_and_remove_values()
    {
        var tree = new Quadtree<int>(100);
        var entry = tree.Insert(1, new Vector2(-50, -50), 1);

        tree.Update(entry, new Vector2(50, 50), 1);

        Query(tree, new Vector2(-50, -50)).ShouldBeEmpty();
        Query(tree, new Vector2(50, 50)).ShouldBe([1]);

        tree.Remove(entry);
        tree.Remove(entry);

        tree.Count.ShouldBe(0);
        Query(tree, new Vector2(50, 50)).ShouldBeEmpty();
        Should.Throw<InvalidOperationException>(() => tree.Update(entry, Vector2.Zero, 1));
    }

    [Theory]
    [InlineData(float.NaN, 1)]
    [InlineData(0, -1)]
    [InlineData(0, float.NaN)]
    public void Insert_should_reject_invalid_circles(float x, float radius)
    {
        var tree = new Quadtree<int>();

        Should.Throw<ArgumentOutOfRangeException>(() => tree.Insert(1, new Vector2(x, 0), radius));
    }

    [Fact]
    public void Query_should_match_a_linear_search()
    {
        var random = new Random(1234);
        var tree = new Quadtree<int>(1000, 6);
        var circles = new Dictionary<int, (Vector2 Center, float Radius, QuadtreeEntry<int> Entry)>();

        Vector2 Point() => new((random.NextSingle() * 2400) - 1200, (random.NextSingle() * 2400) - 1200);
        float Radius() => random.NextSingle() < 0.9f ? random.NextSingle() * 50 : random.NextSingle() * 900;

        for (var i = 0; i < 2000; i++)
        {
            var center = Point();
            var radius = Radius();
            circles[i] = (center, radius, tree.Insert(i, center, radius));
        }

        // Move and remove some, so the tree is not only tested as it was built.
        for (var i = 0; i < 500; i++)
        {
            var center = Point();
            var radius = Radius();
            tree.Update(circles[i].Entry, center, radius);
            circles[i] = (center, radius, circles[i].Entry);
        }

        for (var i = 500; i < 700; i++)
        {
            tree.Remove(circles[i].Entry);
            circles.Remove(i);
        }

        for (var i = 0; i < 500; i++)
        {
            var point = Point();
            var margin = random.NextSingle() * 20;
            var expected = circles
                .Where(x => Vector2.DistanceSquared(x.Value.Center, point) <= (x.Value.Radius + margin) * (x.Value.Radius + margin))
                .Select(x => x.Key)
                .Order()
                .ToList();

            Query(tree, point, margin).ShouldBe(expected);
        }
    }

    [Fact]
    public void Query_should_match_brute_force_while_cells_are_divided_and_emptied()
    {
        var tree = new Quadtree<int>(500);
        var random = new Random(7);
        var circles = new Dictionary<int, (QuadtreeEntry<int> Entry, Vector2 Center, float Radius)>();

        // Clustered, with many on the same spot, and partly outside the divided area.
        Vector2 Point() => random.Next(4) == 0
            ? new Vector2(20, 20)
            : new Vector2(random.Next(-700, 700), random.Next(-700, 700)) / (random.Next(2) == 0 ? 10 : 1);

        for (var i = 0; i < 4000; i++)
        {
            var radius = random.Next(20) == 0 ? 800 : random.Next(0, 60);
            var center = Point();
            var action = circles.Count < 300 ? 0 : random.Next(3);

            if (action == 0)
            {
                circles.Add(i, (tree.Insert(i, center, radius), center, radius));
            }
            else
            {
                var (id, circle) = circles.ElementAt(random.Next(circles.Count));
                if (action == 1)
                {
                    tree.Remove(circle.Entry);
                    circles.Remove(id);
                }
                else
                {
                    tree.Update(circle.Entry, center, radius);
                    circles[id] = (circle.Entry, center, radius);
                }
            }

            if (i % 50 != 0)
            {
                continue;
            }

            var point = Point();
            var expected = circles.Where(x => Vector2.Distance(x.Value.Center, point) <= x.Value.Radius + 5).Select(x => x.Key).Order();
            Query(tree, point, 5).ShouldBe(expected);
            tree.Count.ShouldBe(circles.Count);
        }
    }
}
