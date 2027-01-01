using System.Numerics;
using Moq;

namespace SampSharp.Entities.Extensions.Streaming.Tests;

// Moq derives from the components the same way a game mode can from its own test project.
public class MockableAreaTests
{
    [Fact]
    public void Areas_should_be_mockable()
    {
        var circle = new Mock<DynamicCircle> { CallBase = false };
        circle.Setup(x => x.Contains(Vector3.One)).Returns(true);
        circle.Setup(x => x.Radius).Returns(5);

        circle.Object.Contains(Vector3.One).ShouldBeTrue();
        circle.Object.Radius.ShouldBe(5);
    }

    [Theory]
    [InlineData(typeof(DynamicCircle))]
    [InlineData(typeof(DynamicCylinder))]
    [InlineData(typeof(DynamicSphere))]
    [InlineData(typeof(DynamicRectangle))]
    [InlineData(typeof(DynamicCuboid))]
    [InlineData(typeof(DynamicPolygon))]
    public void Areas_should_be_constructible_by_a_derived_type(Type type)
    {
        var mock = (Mock)Activator.CreateInstance(typeof(Mock<>).MakeGenericType(type))!;

        mock.Object.ShouldNotBeNull();
    }
}
