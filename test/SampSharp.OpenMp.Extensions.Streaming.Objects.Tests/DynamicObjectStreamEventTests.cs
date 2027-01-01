using System.Numerics;
using Microsoft.Extensions.Options;
using Moq;
using SampSharp.Entities.SAMP;

namespace SampSharp.Entities.Extensions.Streaming.Tests;

public class DynamicObjectStreamEventTests
{
    [Fact]
    public void Handlers_should_only_receive_the_type_they_ask_for()
    {
        var entities = TestWorld.CreateEntityManager();
        var handler = new Handler();
        var player = entities.AddPlayer();
        var target = new FakePlayerObject();
        entities.AddComponent(EntityId.NewEntityId(), target);
        var world = new Mock<IWorldService>();
        world.Setup(x => x.CreatePlayerObject(It.IsAny<Player>(), It.IsAny<int>(), It.IsAny<Vector3>(), It.IsAny<Vector3>(),
            It.IsAny<float>(), It.IsAny<EntityId>())).Returns(target);
        var streamer = new DynamicObjectStreamer(entities, world.Object, RealEvents.Create(entities, handler), new FakeTimeProvider(),
            Options.Create(new StreamingOptions()), Options.Create(new DynamicObjectOptions()), new FakeObjectCapacity());
        var item = streamer.CreateObject(980, Vector3.Zero, Vector3.Zero);

        streamer.UpdatePlayer(player, StreamObserver.FromPlayer(player));
        player.Position = new Vector3(5000, 0, 0);
        streamer.UpdatePlayer(player, StreamObserver.FromPlayer(player));

        handler.Log.ShouldBe(["any in", "object in", "any out"]);
    }

    internal sealed class OtherItem() : StreamedComponent(default, 0);

    internal sealed class Handler : ISystem
    {
        public List<string> Log { get; } = [];

        [Event(Name = "OnDynamicStreamIn")]
        public void Any(StreamedComponent item, Player player) => Log.Add("any in");

        [Event(Name = "OnDynamicStreamIn")]
        public void Object(DynamicObject item, Player player) => Log.Add("object in");

        [Event(Name = "OnDynamicStreamIn")]
        public void Other(OtherItem item, Player player) => Log.Add("other in");

        [Event(Name = "OnDynamicStreamOut")]
        public void Out(StreamedComponent item, Player player) => Log.Add("any out");
    }

    private sealed class FakePlayerObject() : PlayerObject(null!, default, default)
    {
        protected override void OnDestroyComponent()
        {
        }
    }
}
