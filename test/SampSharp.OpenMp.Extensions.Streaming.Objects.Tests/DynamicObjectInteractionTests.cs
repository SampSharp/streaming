using System.Numerics;
using Microsoft.Extensions.Options;
using Moq;
using SampSharp.Entities.SAMP;
using SampSharp.OpenMp.Core.Api;

namespace SampSharp.Entities.Extensions.Streaming.Tests;

public class DynamicObjectInteractionTests
{
    private readonly IEntityManager _entities = TestWorld.CreateEntityManager();
    private readonly FakeEventDispatcher _events = new();
    private readonly List<FakePlayerObject> _created = [];
    private readonly DynamicObjectStreamer _streamer;
    private readonly DynamicObjectSystem _system;
    private readonly EditingPlayer _player = new();
    private readonly DynamicObject _item;

    public DynamicObjectInteractionTests()
    {
        _entities.AddComponent(EntityId.NewEntityId(), _player);

        var world = new Mock<IWorldService>();
        world.Setup(x => x.CreatePlayerObject(It.IsAny<Player>(), It.IsAny<int>(), It.IsAny<Vector3>(), It.IsAny<Vector3>(),
            It.IsAny<float>(), It.IsAny<EntityId>())).Returns(() =>
        {
            var target = new FakePlayerObject();
            _entities.AddComponent(EntityId.NewEntityId(), target);
            _created.Add(target);
            return target;
        });

        _streamer = new DynamicObjectStreamer(_entities, world.Object, _events, new FakeTimeProvider(),
            Options.Create(new StreamingOptions()), Options.Create(new DynamicObjectOptions()), new FakeObjectCapacity());
        _system = new DynamicObjectSystem(_streamer, _events);
        _item = _streamer.CreateObject(980, Vector3.Zero, Vector3.Zero, streamDistance: 100);
        Update();
    }

    private void Update()
    {
        _streamer.UpdatePlayer(_player, StreamObserver.FromPlayer(_player));
    }

    [Fact]
    public void An_edited_object_should_stay_streamed_in_until_editing_ends()
    {
        _streamer.Edit(_player, _item).ShouldBeTrue();
        _player.Editing.ShouldBeSameAs(_created[0]);

        _player.Position = new Vector3(5000, 0, 0);
        Update();
        _streamer.IsStreamedIn(_player, _item).ShouldBeTrue();

        _system.OnPlayerObjectEdited(_player, _created[0], ObjectEditResponse.Final, Vector3.One, Vector3.Zero);
        Update();
        _streamer.IsStreamedIn(_player, _item).ShouldBeFalse();
        _events.Names.ShouldContain("OnPlayerEditDynamicObject");
    }

    [Fact]
    public void Editing_an_object_out_of_range_should_stream_it_in()
    {
        var far = _streamer.CreateObject(981, new Vector3(3000, 0, 0), Vector3.Zero, streamDistance: 100);

        _streamer.Edit(_player, far).ShouldBeTrue();
        Update();

        _streamer.IsStreamedIn(_player, far).ShouldBeTrue();
    }

    [Fact]
    public void Events_of_player_objects_should_be_raised_for_the_dynamic_object()
    {
        _system.OnPlayerObjectSelected(_player, _created[0], 980, Vector3.One);
        _system.OnPlayerShotPlayerObject(_player, _created[0], default).ShouldBeTrue();

        _events.Names.ShouldContain("OnPlayerSelectDynamicObject");
        _events.Events[^1].Name.ShouldBe("OnPlayerShootDynamicObject");
        _events.Events[^1].Arguments[1].ShouldBe(_item.Entity);
        _streamer.GetDynamicObject(_player, _created[0]).ShouldBe(_item);
    }

    [Fact]
    public void Events_of_other_player_objects_should_be_ignored()
    {
        var other = new FakePlayerObject();
        _entities.AddComponent(EntityId.NewEntityId(), other);
        _events.Events.Clear();

        _system.OnPlayerObjectSelected(_player, other, 980, Vector3.One);
        _system.OnPlayerShotPlayerObject(_player, other, default).ShouldBeTrue();

        _events.Names.ShouldBeEmpty();
    }

    [Fact]
    public void Changing_the_model_should_create_the_object_again()
    {
        _item.ModelId = 981;

        _created.Count.ShouldBe(2);
        _streamer.GetPlayerObject(_player, _item).ShouldBeSameAs(_created[1]);
    }

    [Fact]
    public void Materials_and_the_target_of_a_movement_should_be_readable()
    {
        _item.SetMaterial(1, 18646, "matcolours", "white");
        _item.Move(new Vector3(10, 0, 0), 5);

        _item.GetMaterial(1).ShouldBeOfType<DynamicObjectMaterial.Texture>().TextureName.ShouldBe("white");
        _item.GetMaterial(2).ShouldBeNull();
        _item.TargetPosition.ShouldBe(new Vector3(10, 0, 0));
    }

    [Fact]
    public void An_object_should_be_attached_to_the_player_object_of_its_parent()
    {
        var child = _streamer.CreateObject(981, Vector3.Zero, Vector3.Zero, streamDistance: 100);
        child.AttachTo(_item, new Vector3(0, 0, 1), Vector3.Zero);
        Update();
        _streamer.Update();

        var childObject = (FakePlayerObject)_streamer.GetPlayerObject(_player, child)!;
        childObject.AttachedTarget.ShouldBeSameAs(_streamer.GetPlayerObject(_player, _item));

        // The parent is created again.
        _item.ModelId = 1000;
        _streamer.Update();

        childObject = (FakePlayerObject)_streamer.GetPlayerObject(_player, child)!;
        childObject.AttachedTarget.ShouldBeSameAs(_streamer.GetPlayerObject(_player, _item));
    }

    [Fact]
    public void An_object_should_be_attached_to_a_player_natively()
    {
        _item.AttachTo(_player, Vector3.One, Vector3.Zero);

        ((FakePlayerObject)_streamer.GetPlayerObject(_player, _item)!).AttachedTarget.ShouldBeSameAs(_player);
    }

    private sealed class EditingPlayer : TestPlayer
    {
        public PlayerObject? Editing { get; private set; }

        public override void Edit(PlayerObject @object) => Editing = @object;
    }

    private sealed class FakePlayerObject() : PlayerObject(null!, default, default)
    {
        public override Vector3 Position { get; set; }

        public object? AttachedTarget { get; private set; }

        public override void AttachTo(Player target, Vector3 offset, Vector3 rotation) => AttachedTarget = target;

        public override void AttachTo(PlayerObject target, Vector3 offset, Vector3 rotation, bool syncRotation) =>
            AttachedTarget = target;

        public override TimeSpan Move(Vector3 position, float speed, Vector3 rotation) => default;

        public override void SetMaterial(int materialIndex, int modelId, string txdName, string textureName, Color materialColor)
        {
        }

        protected override void OnDestroyComponent()
        {
        }
    }
}
