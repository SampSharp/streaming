using System.Numerics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SampSharp.OpenMp.Core.Std.Chrono;

namespace SampSharp.Entities.Extensions.Streaming.Tests;

public class DynamicAreaPlayerUpdateTests
{
    private readonly IEntityManager _entities = TestWorld.CreateEntityManager();
    private readonly FakeEventDispatcher _events = new();
    private readonly DynamicAreaStreamer _streamer;
    private readonly TestPlayer _player;

    public DynamicAreaPlayerUpdateTests()
    {
        _streamer = new DynamicAreaStreamer(_entities, _events, Options.Create(new StreamingOptions()));
        _player = _entities.AddPlayer(new Vector3(1000, 1000, 0));
    }

    private void Update()
    {
        _streamer.UpdatePlayer(_player, StreamObserver.FromPlayer(_player));
    }

    private void Move(float x)
    {
        _player.Position = new Vector3(x, 0, 0);
        _streamer.CheckNearby(_player);
    }

    [Fact]
    public void CheckNearby_should_raise_enter_and_leave_between_updates()
    {
        _streamer.CreateCircle(Vector2.Zero, 2);
        _player.Position = new Vector3(20, 0, 0);
        Update();

        Move(1);
        Move(0);
        Move(5);

        _events.Names.ShouldBe(["OnPlayerEnterDynamicArea", "OnPlayerLeaveDynamicArea"]);
    }

    [Fact]
    public void CheckNearby_should_find_the_areas_again_after_a_teleport()
    {
        _streamer.CreateCircle(new Vector2(500, 0), 2);
        Update();

        Move(500);

        _events.Names.ShouldBe(["OnPlayerEnterDynamicArea"]);
    }

    [Fact]
    public void CheckNearby_should_ignore_areas_which_are_hidden_or_destroyed()
    {
        var hidden = _streamer.CreateCircle(Vector2.Zero, 2);
        var destroyed = _streamer.CreateCircle(Vector2.Zero, 2);
        hidden.HideFor(_player);
        _player.Position = new Vector3(20, 0, 0);
        Update();
        destroyed.Destroy();

        Move(0);

        _events.Names.ShouldBeEmpty();
    }

    [Fact]
    public void CheckNearby_should_do_nothing_for_a_player_which_is_not_tracked()
    {
        _streamer.CreateCircle(Vector2.Zero, 2);

        Move(0);
        Update();
        _streamer.RemovePlayer(_player);
        _events.Events.Clear();
        Move(20);
        Move(0);

        _events.Names.ShouldBeEmpty();
    }

    [Fact]
    public void Player_updates_should_reach_the_area_system()
    {
        _streamer.CreateCircle(Vector2.Zero, 2);
        _player.Position = new Vector3(20, 0, 0);
        Update();
        var dispatcher = RealEvents.Create(_entities, new DynamicAreaSystem(_streamer));

        _player.Position = Vector3.Zero;
        dispatcher.Invoke("OnPlayerUpdate", _player.Entity, default(TimePoint));

        _streamer.GetAreas(_player).Count.ShouldBe(1);
    }
    [Fact]
    public void CheckNearby_should_find_an_area_which_is_added_near_a_player_who_stands_still()
    {
        _player.Position = new Vector3(20, 0, 0);
        _streamer.RefreshPlayer(_player, StreamObserver.FromPlayer(_player));
        _streamer.CreateCircle(Vector2.Zero, 2);
        _streamer.RefreshPlayer(_player, StreamObserver.FromPlayer(_player));

        Move(0);

        _events.Names.ShouldBe(["OnPlayerEnterDynamicArea"]);
    }
}
