using System.Numerics;
using Microsoft.Extensions.Options;
using Moq;
using SampSharp.Entities.SAMP;

namespace SampSharp.Entities.Extensions.Streaming.Tests;

public class DynamicObjectEventTests
{
    [Fact]
    public void Handlers_should_receive_the_components()
    {
        var entities = TestWorld.CreateEntityManager();
        var time = new FakeTimeProvider();
        var handler = new Handler();
        var world = new Mock<IWorldService>();
        var streamer = new DynamicObjectStreamer(entities, world.Object, RealEvents.Create(entities, handler), time,
            Options.Create(new StreamingOptions()), Options.Create(new DynamicObjectOptions()), new FakeObjectCapacity());
        var item = streamer.CreateObject(980, Vector3.Zero, Vector3.Zero);

        item.Move(Vector3.One, 1);
        time.Advance(TimeSpan.FromMinutes(1));
        streamer.Update();

        handler.Moved.ShouldBe([item]);
    }

    internal sealed class Handler : ISystem
    {
        public List<DynamicObject> Moved { get; } = [];

        [Event]
        public void OnDynamicObjectMoved(DynamicObject dynamicObject) => Moved.Add(dynamicObject);
    }
}
