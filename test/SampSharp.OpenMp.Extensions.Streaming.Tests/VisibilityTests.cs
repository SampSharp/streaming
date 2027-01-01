namespace SampSharp.Entities.Extensions.Streaming.Tests;

public class VisibilityTests
{
    [Fact]
    public void An_item_should_be_streamed_in_each_of_its_virtual_worlds_and_interiors()
    {
        var entities = TestWorld.CreateEntityManager();
        var layer = new TestPlayerLayer(new StreamingOptions());
        var player = entities.AddPlayer();
        var item = layer.Add(entities, 0);
        item.SetVirtualWorlds(1, 2);
        item.SetInteriors(0, 3);

        (int World, int Interior, bool Expected)[] cases = [(1, 0, true), (2, 3, true), (0, 0, false), (1, 1, false)];
        foreach (var (world, interior, expected) in cases)
        {
            player.VirtualWorld = world;
            player.Interior = interior;
            layer.UpdatePlayer(player, StreamObserver.FromPlayer(player));
            layer.IsStreamedIn(player, item).ShouldBe(expected, $"world {world}, interior {interior}");
        }
    }

    [Fact]
    public void Setting_one_virtual_world_should_replace_several()
    {
        var item = new TestItem(default, 1);
        item.SetVirtualWorlds(1, 2, 1);
        item.VirtualWorld.ShouldBe(-1);
        item.VirtualWorlds.ShouldBe([1, 2]);

        item.VirtualWorld = 4;
        item.VirtualWorlds.ShouldBe([4]);

        item.SetVirtualWorlds();
        item.VirtualWorlds.ShouldBeEmpty();
        Should.Throw<ArgumentOutOfRangeException>(() => item.SetVirtualWorlds(1, -1));
    }

    private readonly IEntityManager _entities = TestWorld.CreateEntityManager();
    private readonly FakeEventDispatcher _events = new();
    private readonly TestPlayerLayer _layer;
    private readonly TestItem _item;
    private readonly TestPlayer _player;

    public VisibilityTests()
    {
        _layer = new TestPlayerLayer(new StreamingOptions(), _events);
        _item = _layer.Add(_entities, 0);
        _player = _entities.AddPlayer();
    }

    private bool Update(TestPlayer player)
    {
        _layer.UpdatePlayer(player, StreamObserver.FromPlayer(player));
        return _layer.IsStreamedIn(player, _item);
    }

    [Fact]
    public void An_item_should_be_visible_to_everyone_by_default()
    {
        _item.IsVisibleToEveryone.ShouldBeTrue();
        _item.IsVisibleTo(_player).ShouldBeTrue();
    }

    [Fact]
    public void HideForAll_should_also_hide_from_players_which_connect_later()
    {
        _item.HideForAll();
        _item.ShowFor(_player);

        var later = _entities.AddPlayer();

        Update(_player).ShouldBeTrue();
        Update(later).ShouldBeFalse();
        _item.IsVisibleToEveryone.ShouldBeFalse();
    }

    [Fact]
    public void HideFor_should_only_exclude_that_player()
    {
        _item.HideFor(_player);

        var later = _entities.AddPlayer();

        Update(_player).ShouldBeFalse();
        Update(later).ShouldBeTrue();
        _item.IsVisibleToEveryone.ShouldBeFalse();

        _item.ShowFor(_player);

        _item.IsVisibleToEveryone.ShouldBeTrue();
        Update(_player).ShouldBeTrue();
    }

    [Fact]
    public void ShowForAll_should_forget_the_hidden_players()
    {
        _item.HideFor(_player);
        _item.ShowForAll();

        _item.IsVisibleToEveryone.ShouldBeTrue();
        Update(_player).ShouldBeTrue();
    }

    [Fact]
    public void ForgetPlayer_should_drop_the_choice_for_that_player()
    {
        _item.HideForAll();
        _item.ShowFor(_player);

        _layer.ForgetPlayer(_player);

        _item.IsVisibleTo(_player).ShouldBeFalse();
    }

    [Fact]
    public void Stream_events_should_be_raised_when_visibility_changes()
    {
        Update(_player);
        _item.HideFor(_player);
        Update(_player);

        _events.Names.ShouldBe(["OnDynamicStreamIn", "OnDynamicStreamOut"]);
        _events.Events[1].Arguments.ShouldBe([_item.Entity, _player.Entity]);
    }
}
