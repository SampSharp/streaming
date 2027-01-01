using System.Numerics;
using SampSharp.Entities.SAMP;

namespace SampSharp.Entities.Extensions.Streaming.Tests;

public class PlayerStreamLayerTests
{
    private readonly IEntityManager _entities = TestWorld.CreateEntityManager();
    private readonly TestPlayerLayer _layer = new(new StreamingOptions { StreamOutMargin = 10 });
    private readonly TestPlayer _player;

    public PlayerStreamLayerTests()
    {
        _player = _entities.AddPlayer();
    }

    private void Update()
    {
        _layer.UpdatePlayer(_player, StreamObserver.FromPlayer(_player));
    }

    [Fact]
    public void UpdatePlayer_should_stream_in_only_what_is_in_range()
    {
        var near = _layer.Add(_entities, 100);
        var far = _layer.Add(_entities, 101);

        Update();

        _layer.IsStreamedIn(_player, near).ShouldBeTrue();
        _layer.IsStreamedIn(_player, far).ShouldBeFalse();
    }

    [Fact]
    public void UpdatePlayer_should_use_the_margin_before_streaming_out()
    {
        var item = _layer.Add(_entities, 0);
        Update();

        _player.Position = new Vector3(110, 0, 0);
        Update();
        _layer.IsStreamedIn(_player, item).ShouldBeTrue();

        _player.Position = new Vector3(111, 0, 0);
        Update();
        _layer.IsStreamedIn(_player, item).ShouldBeFalse();
        _layer.Log.ShouldBe(["in 0", "out 0"]);
    }

    [Fact]
    public void UpdatePlayer_should_keep_the_nearest_within_the_limit()
    {
        _layer.Max = 2;
        var third = _layer.Add(_entities, 30);
        _layer.Add(_entities, 10);
        _layer.Add(_entities, 20);

        Update();

        _layer.Log.Order().ShouldBe(["in 10", "in 20"]);
        _layer.IsStreamedIn(_player, third).ShouldBeFalse();
    }

    [Fact]
    public void UpdatePlayer_should_prefer_priority_over_distance()
    {
        _layer.Max = 1;
        _layer.Add(_entities, 10);
        var important = _layer.Add(_entities, 90);
        important.Priority = 1;

        Update();

        _layer.Log.ShouldBe(["in 90"]);
    }

    [Fact]
    public void UpdatePlayer_should_not_swap_items_which_are_about_equally_far()
    {
        _layer.Max = 1;
        _layer.Add(_entities, 20);
        _layer.Add(_entities, -25);
        Update();

        _player.Position = new Vector3(-5, 0, 0);
        Update();

        _layer.Log.ShouldBe(["in 20"]);
    }

    [Fact]
    public void UpdatePlayer_should_stream_out_before_streaming_in()
    {
        _layer.Max = 1;
        _layer.Add(_entities, 0);
        _layer.Add(_entities, 200);
        Update();

        _player.Position = new Vector3(200, 0, 0);
        Update();

        _layer.Log.ShouldBe(["in 0", "out 0", "in 200"]);
    }

    [Theory]
    [InlineData(-1, -1, true)]
    [InlineData(5, 2, true)]
    [InlineData(4, -1, false)]
    [InlineData(-1, 3, false)]
    public void UpdatePlayer_should_respect_virtual_world_and_interior(int virtualWorld, int interior, bool expected)
    {
        _player.VirtualWorld = 5;
        _player.Interior = 2;
        var item = _layer.Add(_entities, 0);
        item.VirtualWorld = virtualWorld;
        item.Interior = interior;

        Update();

        _layer.IsStreamedIn(_player, item).ShouldBe(expected);
    }

    [Fact]
    public void UpdatePlayer_should_stream_out_disabled_and_filtered_items()
    {
        var disabled = _layer.Add(_entities, 1);
        var filtered = _layer.Add(_entities, 2);
        Update();

        disabled.IsEnabled = false;
        filtered.Filter = _ => false;
        Update();

        _layer.IsStreamedIn(_player, disabled).ShouldBeFalse();
        _layer.IsStreamedIn(_player, filtered).ShouldBeFalse();
    }

    [Fact]
    public void UpdatePlayer_should_follow_an_item_which_moves()
    {
        var item = _layer.Add(_entities, 5000);
        Update();
        _layer.IsStreamedIn(_player, item).ShouldBeFalse();

        item.Position = Vector3.Zero;
        Update();

        _layer.IsStreamedIn(_player, item).ShouldBeTrue();
    }

    [Fact]
    public void UpdatePlayer_should_retry_an_item_which_could_not_be_created()
    {
        var item = _layer.Add(_entities, 0);
        _layer.FailStreamIn = true;
        Update();
        _layer.IsStreamedIn(_player, item).ShouldBeFalse();

        _layer.FailStreamIn = false;
        Update();

        _layer.IsStreamedIn(_player, item).ShouldBeTrue();
    }

    [Fact]
    public void Destroying_an_item_should_stream_it_out()
    {
        var item = _layer.Add(_entities, 0);
        Update();

        item.Destroy();

        _layer.Log.ShouldBe(["in 0", "out 0"]);
        _layer.Items.Items.ShouldBeEmpty();
    }

    [Fact]
    public void UpdatePlayer_should_skip_items_destroyed_by_an_event_handler()
    {
        var first = _layer.Add(_entities, 1);
        var second = _layer.Add(_entities, 2);
        _layer.StreamedInCallback = (_, item) => (item == first ? second : first).Destroy();

        Update();

        _layer.Log.Count.ShouldBe(1);
        _layer.Items.Items.Count.ShouldBe(1);
    }

    [Fact]
    public void UpdatePlayer_should_stop_when_an_event_handler_removes_the_player()
    {
        _layer.Add(_entities, 1);
        _layer.Add(_entities, 2);
        _layer.StreamedInCallback = (player, _) => _layer.RemovePlayer(player);

        Update();

        _layer.Log.Count.ShouldBe(2);
        _layer.Log[1].ShouldStartWith("out");
    }

    [Fact]
    public void UpdatePlayer_should_ignore_a_nested_update_of_the_same_player()
    {
        _layer.Add(_entities, 1);
        _layer.StreamedInCallback = (_, _) => Update();

        Update();

        _layer.Log.ShouldBe(["in 1"]);
    }

    [Fact]
    public void RemovePlayer_should_stream_everything_out()
    {
        _layer.Add(_entities, 1);
        Update();

        _layer.RemovePlayer(_player);

        _layer.Log.ShouldBe(["in 1", "out 1"]);
    }

    [Fact]
    public void A_spectating_player_should_stream_around_the_camera()
    {
        var item = _layer.Add(_entities, 1000);
        _player.CurrentState = PlayerState.Spectating;
        _player.CameraPosition = new Vector3(1000, 0, 0);

        Update();

        _layer.IsStreamedIn(_player, item).ShouldBeTrue();
    }

    [Fact]
    public void Add_should_reject_an_item_which_is_already_indexed()
    {
        var item = _layer.Add(_entities, 0);

        Should.Throw<InvalidOperationException>(() => _layer.Items.Add(item));
    }

    [Fact]
    public void StreamedComponent_should_reject_invalid_values()
    {
        var item = _layer.Add(_entities, 0);

        Should.Throw<ArgumentOutOfRangeException>(() => item.Position = new Vector3(float.NaN, 0, 0));
        Should.Throw<ArgumentOutOfRangeException>(() => item.StreamDistance = -1);
        Should.Throw<ArgumentOutOfRangeException>(() => item.VirtualWorld = -2);
        item.StreamDistance = float.PositiveInfinity;
    }

    [Fact]
    public void Destroying_the_entity_of_an_item_should_remove_it()
    {
        var item = _layer.Add(_entities, 0);
        Update();

        _entities.Destroy(item.Entity);

        _layer.Items.Items.ShouldBeEmpty();
        _layer.Log.ShouldBe(["in 0", "out 0"]);
    }
}
