using System.Numerics;
using Microsoft.Extensions.Options;
using Moq;
using SampSharp.Entities.SAMP;
using SampSharp.OpenMp.Core.Api;
using BodyPart = SampSharp.Entities.SAMP.BodyPart;

namespace SampSharp.Entities.Extensions.Streaming.Tests;

public class DynamicActorEventTests
{
    [Fact]
    public void Damage_of_SampSharp_should_reach_the_system()
    {
        var entities = TestWorld.CreateEntityManager();
        var events = new FakeEventDispatcher();
        var world = new Mock<IWorldService>();
        world.Setup(x => x.CreateActor(It.IsAny<int>(), It.IsAny<Vector3>(), It.IsAny<float>(), It.IsAny<EntityId>()))
            .Returns(() =>
            {
                var actor = new FakeActor();
                entities.AddComponent(EntityId.NewEntityId(), actor);
                return actor;
            });
        var streamer = new DynamicActorStreamer(entities, world.Object, events, Options.Create(new StreamingOptions()),
            Options.Create(new DynamicActorOptions()), new FakeActorCapacity(), new FakeActorNetwork());
        var item = streamer.CreateActor(71, Vector3.Zero, 0);
        var player = entities.AddPlayer();
        streamer.UpdatePlayer(player, StreamObserver.FromPlayer(player));
        streamer.Update();
        var dispatcher = RealEvents.Create(entities, new DynamicActorSystem(streamer));

        dispatcher.Invoke("OnPlayerGiveDamageActor", player.Entity, streamer.GetActor(item)!.Entity, 5f, 24u, BodyPart.Head);

        events.Names.ShouldContain("OnPlayerGiveDamageDynamicActor");
    }

    private sealed class FakeActor() : Actor(default, default)
    {
        public override int Id => 0;
        public override Vector3 Position { get; set; }
        public override int VirtualWorld { get; set; }
        public override float Angle { get; set; }
        public override int Skin { get; set; }
        public override float Health { get; set; }
        public override bool IsInvulnerable { get; set; }
    }
}
