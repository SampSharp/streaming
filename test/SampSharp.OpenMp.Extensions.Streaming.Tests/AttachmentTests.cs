using System.Numerics;

namespace SampSharp.Entities.Extensions.Streaming.Tests;

public class AttachmentTests
{
    private readonly IEntityManager _entities = TestWorld.CreateEntityManager();
    private readonly TestPlayerLayer _layer = new(new StreamingOptions());
    private readonly TestPlayer _viewer;
    private readonly TestPlayer _target;
    private readonly TestItem _item;

    public AttachmentTests()
    {
        _viewer = _entities.AddPlayer();
        _target = _entities.AddPlayer(new Vector3(1000, 0, 0));
        _item = _layer.Add(_entities, 0);
    }

    private bool Update()
    {
        _layer.Update();
        _layer.UpdatePlayer(_viewer, StreamObserver.FromPlayer(_viewer));
        return _layer.IsStreamedIn(_viewer, _item);
    }

    [Fact]
    public void An_attached_item_should_be_streamed_where_its_target_is()
    {
        _item.AttachTo(_target, new Vector3(0, 1, 0));
        Update().ShouldBeFalse();

        _target.Position = Vector3.Zero;

        Update().ShouldBeTrue();
        _item.Position.ShouldBe(new Vector3(0, 1, 0));
    }

    [Fact]
    public void Setting_the_position_should_detach_the_item()
    {
        _item.AttachTo(_target);

        _item.Position = Vector3.Zero;
        Update();

        _item.AttachedTo.ShouldBeNull();
        _item.Position.ShouldBe(Vector3.Zero);
    }

    [Fact]
    public void An_item_should_stay_where_its_destroyed_target_was()
    {
        _item.AttachTo(_target);
        Update();

        _entities.Destroy(_target.Entity);
        Update();

        _item.AttachedTo.ShouldBeNull();
        _item.Position.ShouldBe(new Vector3(1000, 0, 0));
    }

    [Fact]
    public void Items_cannot_be_attached_in_a_circle()
    {
        var other = _layer.Add(_entities, 1);
        other.AttachTo(_item);

        Should.Throw<ArgumentException>(() => _item.AttachTo(other));
    }
}
