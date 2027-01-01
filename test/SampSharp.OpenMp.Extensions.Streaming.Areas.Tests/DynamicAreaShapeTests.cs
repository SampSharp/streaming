using System.Numerics;
using Microsoft.Extensions.Options;

namespace SampSharp.Entities.Extensions.Streaming.Tests;

public class DynamicAreaShapeTests
{
    private readonly DynamicAreaStreamer _areas = new(TestWorld.CreateEntityManager(), new FakeEventDispatcher(),
        Options.Create(new StreamingOptions()));

    [Theory]
    [InlineData(3, 4, 100, true)]
    [InlineData(3, 4.1f, 0, false)]
    public void Circle_should_ignore_height(float x, float y, float z, bool expected)
    {
        _areas.CreateCircle(Vector2.Zero, 5).Contains(new Vector3(x, y, z)).ShouldBe(expected);
    }

    [Theory]
    [InlineData(0, 0, 5, true)]
    [InlineData(0, 3, 4.1f, false)]
    public void Sphere_should_include_height(float x, float y, float z, bool expected)
    {
        _areas.CreateSphere(Vector3.Zero, 5).Contains(new Vector3(x, y, z)).ShouldBe(expected);
    }

    [Theory]
    [InlineData(5, 0, 10, true)]
    [InlineData(0, 0, -1, false)]
    [InlineData(0, 0, 11, false)]
    public void Cylinder_should_limit_height(float x, float y, float z, bool expected)
    {
        _areas.CreateCylinder(Vector2.Zero, 5, 0, 10).Contains(new Vector3(x, y, z)).ShouldBe(expected);
    }

    [Theory]
    [InlineData(0, 0, true)]
    [InlineData(10, 20, true)]
    [InlineData(10.1f, 5, false)]
    public void Rectangle_should_include_its_edges(float x, float y, bool expected)
    {
        _areas.CreateRectangle(Vector2.Zero, new Vector2(10, 20)).Contains(new Vector3(x, y, 500)).ShouldBe(expected);
    }

    [Theory]
    [InlineData(5, true)]
    [InlineData(11, false)]
    public void Cuboid_should_limit_height(float z, bool expected)
    {
        _areas.CreateCuboid(Vector3.Zero, new Vector3(10)).Contains(new Vector3(5, 5, z)).ShouldBe(expected);
    }

    [Theory]
    [InlineData(2, 2, 0, true)]
    [InlineData(8, 2, 0, true)]
    [InlineData(8, 8, 0, false)]
    [InlineData(-1, 2, 0, false)]
    [InlineData(2, 2, 6, false)]
    public void Polygon_should_handle_concave_shapes(float x, float y, float z, bool expected)
    {
        // An L shape
        Vector2[] points = [new(0, 0), new(10, 0), new(10, 5), new(5, 5), new(5, 10), new(0, 10)];

        _areas.CreatePolygon(points, -5, 5).Contains(new Vector3(x, y, z)).ShouldBe(expected);
    }

    [Fact]
    public void Shapes_should_reject_invalid_input()
    {
        Should.Throw<ArgumentException>(() => _areas.CreatePolygon([Vector2.Zero, Vector2.One]));
        Should.Throw<ArgumentException>(() => _areas.CreateRectangle(Vector2.One, Vector2.Zero));
        Should.Throw<ArgumentException>(() => _areas.CreateCylinder(Vector2.Zero, 1, 2, 1));
        Should.Throw<ArgumentOutOfRangeException>(() => _areas.CreateCircle(Vector2.Zero, -1));
    }
}
