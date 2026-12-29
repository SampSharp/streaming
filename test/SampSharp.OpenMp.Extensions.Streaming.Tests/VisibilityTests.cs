namespace SampSharp.Entities.SAMP.Streaming.Tests;

public class VisibilityTests
{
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
