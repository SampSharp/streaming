using System.Numerics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Moq;
using SampSharp.Entities.SAMP;

namespace SampSharp.Entities.Extensions.Streaming.Tests;

public class DynamicObjectStreamerTests
{
    private readonly IEntityManager _entities = TestWorld.CreateEntityManager();
    private readonly FakeEventDispatcher _events = new();
    private readonly FakeTimeProvider _time = new();
    private readonly List<TestPlayerObject> _created = [];
    private readonly DynamicObjectStreamer _streamer;
    private readonly TestPlayer _player;

    public DynamicObjectStreamerTests()
    {
        var world = new Mock<IWorldService>();
        world.Setup(x => x.CreatePlayerObject(It.IsAny<Player>(), It.IsAny<int>(), It.IsAny<Vector3>(), It.IsAny<Vector3>(),
                It.IsAny<float>(), It.IsAny<EntityId>()))
            .Returns((Player _, int model, Vector3 position, Vector3 rotation, float _, EntityId parent) =>
            {
                var target = new TestPlayerObject { Model = model, Position = position, CreatedRotation = rotation };
                _entities.AddComponent(EntityId.NewEntityId(), parent, target);
                _created.Add(target);
                return target;
            });

        _streamer = new DynamicObjectStreamer(_entities, world.Object, _events, _time, Options.Create(new StreamingOptions()),
            Options.Create(new DynamicObjectOptions()), new FakeObjectCapacity());
        _player = _entities.AddPlayer();
    }

    private void Update()
    {
        _streamer.UpdatePlayer(_player, StreamObserver.FromPlayer(_player));
    }

    private DynamicObject Create(float x = 0)
    {
        return _streamer.CreateObject(19300, new Vector3(x, 0, 0), new Vector3(0, 0, 90));
    }

    [Fact]
    public void Update_should_create_and_destroy_the_player_object()
    {
        var item = Create();
        Update();

        var target = _streamer.GetPlayerObject(_player, item).ShouldBeOfType<TestPlayerObject>();
        target.Model.ShouldBe(19300);
        target.Parent.ShouldBe(_player.Entity);

        _player.Position = new Vector3(1000, 0, 0);
        Update();

        target.IsComponentAlive.ShouldBeFalse();
        _events.Names.ShouldBe(["OnDynamicStreamIn", "OnDynamicStreamOut"]);
        _events.Events[0].Arguments.ShouldBe([item.Entity, _player.Entity]);
    }

    [Fact]
    public void Destroying_the_object_should_destroy_the_player_object()
    {
        var item = Create();
        Update();

        item.Destroy();

        _created.Single().IsComponentAlive.ShouldBeFalse();
    }

    [Fact]
    public void RemovePlayer_should_cope_with_a_destroyed_player_entity()
    {
        Create();
        Update();
        _player.DestroyEntity();

        Should.NotThrow(() => _streamer.RemovePlayer(_player));
    }

    [Fact]
    public void Material_and_collision_should_be_applied_now_and_on_every_stream_in()
    {
        var item = Create();
        item.SetMaterial(1, 18646, "matcolours", "red");
        item.HasCameraCollision = false;
        Update();
        item.SetMaterialText(0, "hi", ObjectMaterialSize.X256X128, "Arial", 24, true, default, default, default);

        // A change applies all materials again.
        _created[0].Materials.ShouldBe([1, 1, 0]);
        _created[0].CollisionDisabled.ShouldBeTrue();
    }

    [Fact]
    public void Position_should_update_the_player_object_in_place()
    {
        var item = Create();
        Update();

        item.Position = new Vector3(5, 0, 0);

        _created.Single().Position.ShouldBe(new Vector3(5, 0, 0));
    }

    [Fact]
    public void Rotation_should_recreate_the_player_object()
    {
        var item = Create();
        Update();

        item.Rotation = new Vector3(0, 0, 180);

        _created.Count.ShouldBe(2);
        _created[0].IsComponentAlive.ShouldBeFalse();
        _created[1].CreatedRotation.ShouldBe(new Vector3(0, 0, 180));
    }

    [Fact]
    public void Move_should_interpolate_and_raise_an_event_on_arrival()
    {
        var item = Create();
        Update();

        item.Move(new Vector3(10, 0, 0), 5).ShouldBe(TimeSpan.FromSeconds(2));
        _time.Advance(TimeSpan.FromSeconds(1));
        _streamer.Update();

        item.Position.ShouldBe(new Vector3(5, 0, 0));
        _created[0].MoveTarget.ShouldBe(new Vector3(10, 0, 0));
        _events.Names.ShouldNotContain("OnDynamicObjectMoved");

        _time.Advance(TimeSpan.FromSeconds(1));
        _streamer.Update();
        _streamer.Update();

        item.IsMoving.ShouldBeFalse();
        item.Position.ShouldBe(new Vector3(10, 0, 0));
        _events.Names.Count(x => x == "OnDynamicObjectMoved").ShouldBe(1);
    }

    [Fact]
    public void A_late_stream_in_should_continue_the_movement()
    {
        var item = Create();
        item.Move(new Vector3(10, 0, 0), 5);
        _time.Advance(TimeSpan.FromSeconds(1));

        Update();

        _created[0].Position.ShouldBe(new Vector3(5, 0, 0));
        _created[0].MoveTarget.ShouldBe(new Vector3(10, 0, 0));
    }

    [Fact]
    public void A_moving_object_should_stream_in_where_it_is()
    {
        var item = Create();
        item.Move(new Vector3(2000, 0, 0), 1000);
        _player.Position = new Vector3(2000, 0, 0);
        _time.Advance(TimeSpan.FromSeconds(1.9));

        _streamer.Update();
        Update();

        _streamer.IsStreamedIn(_player, item).ShouldBeTrue();
    }

    [Fact]
    public void Stop_should_keep_the_current_position()
    {
        var item = Create();
        item.Move(new Vector3(10, 0, 0), 5);
        _time.Advance(TimeSpan.FromSeconds(1));

        item.Stop();
        _time.Advance(TimeSpan.FromSeconds(1));
        _streamer.Update();

        item.Position.ShouldBe(new Vector3(5, 0, 0));
        _events.Names.ShouldNotContain("OnDynamicObjectMoved");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(float.NaN)]
    public void Move_should_reject_an_invalid_speed(float speed)
    {
        var item = Create();

        Should.Throw<ArgumentOutOfRangeException>(() => item.Move(Vector3.One, speed));
    }

    [Fact]
    public void AddDynamicObjects_should_register_the_service_as_a_stream_layer()
    {
        using var provider = new ServiceCollection()
            .AddDynamicObjects(o => o.MaxStreamedPerPlayer = 3)
            .AddDynamicObjects()
            .AddSingleton(_entities)
            .AddSingleton(Mock.Of<IWorldService>())
            .AddSingleton<IEventDispatcher>(_events)
            .AddSingleton<IObjectCapacity>(new FakeObjectCapacity())
            .BuildServiceProvider();

        var service = provider.GetRequiredService<IDynamicObjectService>();

        provider.GetServices<IStreamLayer>().Single().ShouldBeSameAs(service);
        provider.GetRequiredService<IOptions<DynamicObjectOptions>>().Value.MaxStreamedPerPlayer.ShouldBe(3);
    }

    [Fact]
    public void An_object_should_be_an_entity_which_is_removed_with_its_parent()
    {
        var parent = EntityId.NewEntityId();
        _entities.AddComponent(parent, new TestPlayer());
        var item = _streamer.CreateObject(19300, Vector3.Zero, Vector3.Zero, parent: parent);
        Update();

        _entities.GetComponent<DynamicObject>(item.Entity).ShouldBeSameAs(item);
        item.Parent.ShouldBe(parent);

        _entities.Destroy(parent);

        item.IsComponentAlive.ShouldBeFalse();
        _created.Single().IsComponentAlive.ShouldBeFalse();
        _streamer.IsStreamedIn(_player, item).ShouldBeFalse();
    }

    private sealed class TestPlayerObject() : PlayerObject(null!, default, default)
    {
        private Vector3 _position;

        public int Model { get; init; }
        public Vector3 CreatedRotation { get; init; }
        public Vector3 MoveTarget { get; private set; }
        public bool CollisionDisabled { get; private set; }
        public List<int> Materials { get; } = [];

        public override Vector3 Position
        {
            get => _position;
            set => _position = value;
        }

        public override TimeSpan Move(Vector3 position, float speed, Vector3 rotation)
        {
            MoveTarget = position;
            return default;
        }

        public override void DisableCameraCollisions() => CollisionDisabled = true;

        public override void SetMaterial(int materialIndex, int modelId, string txdName, string textureName, Color materialColor)
        {
            Materials.Add(materialIndex);
        }

        public override void SetMaterialText(int materialIndex, string text, ObjectMaterialSize materialSize, string fontface,
            int fontSize, bool bold, Color foreColor, Color backColor, ObjectMaterialTextAlign textAlignment)
        {
            Materials.Add(materialIndex);
        }

        protected override void OnDestroyComponent()
        {
        }
    }
}
