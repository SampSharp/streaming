using System.Numerics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Moq;
using SampSharp.Entities.SAMP;
using SampSharp.OpenMp.Core.Api;
using BodyPart = SampSharp.Entities.SAMP.BodyPart;

namespace SampSharp.Entities.Extensions.Streaming.Tests;

public class DynamicActorStreamerTests
{
    private readonly IEntityManager _entities = TestWorld.CreateEntityManager();
    private readonly FakeEventDispatcher _events = new();
    private readonly List<TestActor> _created = [];
    private readonly DynamicActorStreamer _streamer;
    private readonly TestPlayer _player;
    private readonly FakeActorNetwork _network = new();

    public DynamicActorStreamerTests()
    {
        var world = new Mock<IWorldService>();
        world.Setup(x => x.CreateActor(It.IsAny<int>(), It.IsAny<Vector3>(), It.IsAny<float>(), It.IsAny<EntityId>()))
            .Returns((int skin, Vector3 position, float angle, EntityId _) =>
            {
                var actor = new TestActor(_created.Count) { Skin = skin, Position = position, Angle = angle };
                _entities.AddComponent(EntityId.NewEntityId(), actor);
                _created.Add(actor);
                return actor;
            });

        _streamer = new DynamicActorStreamer(_entities, world.Object, _events, Options.Create(new StreamingOptions()),
            Options.Create(new DynamicActorOptions()), new FakeActorCapacity(), _network);
        _player = _entities.AddPlayer();
    }

    private void Update(params TestPlayer[] players)
    {
        foreach (var player in players.Length > 0 ? players : [_player])
        {
            _streamer.UpdatePlayer(player, StreamObserver.FromPlayer(player));
        }

        _streamer.Update();
    }

    [Fact]
    public void Update_should_create_one_actor_for_all_players()
    {
        var item = _streamer.CreateActor(71, new Vector3(1, 2, 3), 90, virtualWorld: 0);
        item.ApplyAnimation("PED", "IDLE", 4.1f, true, false, false, false, TimeSpan.Zero);

        Update(_player, _entities.AddPlayer());

        var actor = _created.ShouldHaveSingleItem();
        actor.Skin.ShouldBe(71);
        actor.Angle.ShouldBe(90);
        actor.Health.ShouldBe(100);
        actor.IsInvulnerable.ShouldBeTrue();
        actor.Animations.ShouldBe(["IDLE"]);
        _streamer.GetActor(item).ShouldBeSameAs(actor);
    }

    [Fact]
    public void Update_should_destroy_the_actor_when_nobody_is_near_and_recreate_it()
    {
        var item = _streamer.CreateActor(71, Vector3.Zero, 0);
        Update();
        _player.Position = new Vector3(1000, 0, 0);
        Update();

        _created[0].IsComponentAlive.ShouldBeFalse();
        _streamer.GetActor(item).ShouldBeNull();

        item.Health = 50;
        _player.Position = Vector3.Zero;
        Update();

        _created[1].Health.ShouldBe(50);
    }

    [Fact]
    public void Changes_should_be_applied_to_the_existing_actor()
    {
        var item = _streamer.CreateActor(71, Vector3.Zero, 0);
        Update();

        item.Skin = 72;
        item.Angle = 45;
        item.Position = new Vector3(1, 0, 0);
        item.VirtualWorld = 3;
        item.IsInvulnerable = false;

        var actor = _created.ShouldHaveSingleItem();
        actor.Skin.ShouldBe(72);
        actor.Angle.ShouldBe(45);
        actor.Position.ShouldBe(new Vector3(1, 0, 0));
        actor.VirtualWorld.ShouldBe(3);
        actor.IsInvulnerable.ShouldBeFalse();
    }

    [Fact]
    public void VirtualWorld_should_not_allow_every_world()
    {
        Should.Throw<ArgumentOutOfRangeException>(() => _streamer.CreateActor(71, Vector3.Zero, 0, virtualWorld: -1));
    }

    [Fact]
    public void Native_stream_events_should_raise_events_for_dynamic_actors_only()
    {
        var item = _streamer.CreateActor(71, Vector3.Zero, 0);
        Update();
        var other = new TestActor(100);
        _entities.AddComponent(EntityId.NewEntityId(), other);

        var system = new DynamicActorSystem(_streamer);
        system.OnActorStreamIn(other, _player);
        system.OnActorStreamIn(_created[0], _player);
        system.OnActorStreamOut(_created[0], _player);

        _events.Names.ShouldBe(["OnDynamicStreamIn", "OnDynamicStreamOut"]);
        _events.Events[0].Arguments.ShouldBe([item.Entity, _player.Entity]);
    }

    [Fact]
    public void Destroying_an_actor_for_distance_should_raise_stream_out_for_who_saw_it()
    {
        _streamer.CreateActor(71, Vector3.Zero, 0);
        Update();
        _streamer.OnNativeStreamIn(_created[0], _player);

        _player.Position = new Vector3(1000, 0, 0);
        Update();

        _events.Names.ShouldBe(["OnDynamicStreamIn", "OnDynamicStreamOut"]);
    }

    [Fact]
    public void A_hidden_actor_should_not_be_shown_to_the_player()
    {
        var other = _entities.AddPlayer();
        var item = _streamer.CreateActor(71, Vector3.Zero, 0);
        item.HideFor(_player);
        Update(_player, other);

        _streamer.AllowShow(0, _player).ShouldBeFalse();
        _streamer.AllowShow(0, other).ShouldBeTrue();
        _streamer.OnNativeStreamIn(_created[0], _player);
        _streamer.OnNativeStreamIn(_created[0], other);
        _streamer.OnDamage(_player, _created[0], 5, 24, BodyPart.Head);

        var raised = _events.Events.ShouldHaveSingleItem();
        raised.Arguments.ShouldBe([item.Entity, other.Entity]);
    }

    [Fact]
    public void Actors_of_the_game_mode_should_always_be_shown()
    {
        _streamer.AllowShow(5, _player).ShouldBeTrue();
    }

    [Fact]
    public void Changing_the_visibility_should_stream_the_actor_in_again()
    {
        var item = _streamer.CreateActor(71, Vector3.Zero, 0);
        var other = _entities.AddPlayer();
        Update(_player, other);
        var actor = _created[0];
        actor.StreamedFor.Add(_player);
        _streamer.OnNativeStreamIn(actor, _player);
        Update(_player, other);
        _network.StreamedOut.ShouldBeEmpty();

        item.HideFor(_player);
        Update(_player, other);

        _network.StreamedOut.ShouldBe([(actor, _player)]);
        _events.Names.ShouldBe(["OnDynamicStreamIn", "OnDynamicStreamOut"]);

        // open.mp streams it in again, but it is not shown.
        _streamer.AllowShow(0, _player).ShouldBeFalse();
        Update(_player, other);
        _network.StreamedOut.Count.ShouldBe(1);

        item.ShowFor(_player);
        Update(_player, other);

        _network.StreamedOut.Count.ShouldBe(2);
        _streamer.AllowShow(0, _player).ShouldBeTrue();
    }

    [Fact]
    public void OnDamage_should_raise_an_event_for_dynamic_actors_only()
    {
        var item = _streamer.CreateActor(71, Vector3.Zero, 0);
        Update();
        var other = new TestActor(100);
        _entities.AddComponent(EntityId.NewEntityId(), other);

        _streamer.OnDamage(_player, other, 5, 24, BodyPart.Head);
        _streamer.OnDamage(_player, _created[0], 5, 24, BodyPart.Head);

        var raised = _events.Events.Where(x => x.Name == "OnPlayerGiveDamageDynamicActor").ShouldHaveSingleItem();
        raised.Arguments.ShouldBe([_player.Entity, item.Entity, 5f, 24u, BodyPart.Head]);
    }

    [Fact]
    public void AddDynamicActors_should_register_the_service_and_the_system_once()
    {
        var services = new ServiceCollection().AddDynamicActors().AddDynamicActors();

        services.Count(x => x.ServiceType == typeof(DynamicActorSystem)).ShouldBe(1);

        using var provider = services
            .AddSingleton(_entities)
            .AddSingleton(Mock.Of<IWorldService>())
            .AddSingleton<IEventDispatcher>(_events)
            .AddSingleton<IActorCapacity>(new FakeActorCapacity())
            .AddSingleton<IActorNetwork>(_network)
            .BuildServiceProvider();

        provider.GetServices<IStreamLayer>().Single().ShouldBeSameAs(provider.GetRequiredService<IDynamicActorService>());
    }

    private sealed class TestActor(int id) : Actor(default, default)
    {
        private Vector3 _position;

        public HashSet<Player> StreamedFor { get; } = [];
        public override int Id => id;
        public override bool IsStreamedIn(Player player) => StreamedFor.Contains(player);

        public List<string> Animations { get; } = [];
        public override Vector3 Position { get => _position; set => _position = value; }
        public override int VirtualWorld { get; set; }
        public override float Angle { get; set; }
        public override int Skin { get; set; }
        public override float Health { get; set; }
        public override bool IsInvulnerable { get; set; }

        public override void ApplyAnimation(string library, string name, float fDelta, bool loop, bool lockX, bool lockY,
            bool freeze, TimeSpan time) => Animations.Add(name);

        public override void ClearAnimations() => Animations.Clear();

        protected override void OnDestroyComponent()
        {
        }
    }
}
