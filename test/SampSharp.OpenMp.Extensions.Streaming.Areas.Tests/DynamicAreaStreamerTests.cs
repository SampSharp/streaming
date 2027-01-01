using System.Numerics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SampSharp.Entities.SAMP;

namespace SampSharp.Entities.Extensions.Streaming.Tests;

public class DynamicAreaStreamerTests
{
    private readonly IEntityManager _entities = TestWorld.CreateEntityManager();
    private readonly FakeEventDispatcher _events = new();
    private readonly DynamicAreaStreamer _streamer;
    private readonly TestPlayer _player;

    public DynamicAreaStreamerTests()
    {
        _streamer = new DynamicAreaStreamer(_entities, _events, Options.Create(new StreamingOptions()));
        _player = _entities.AddPlayer(new Vector3(1000, 1000, 0));
    }

    private void MoveTo(float x, float y = 0, float z = 0)
    {
        _player.Position = new Vector3(x, y, z);
        _streamer.UpdatePlayer(_player, StreamObserver.FromPlayer(_player));
    }

    [Fact]
    public void Update_should_raise_enter_and_leave_once()
    {
        var area = _streamer.CreateSphere(Vector3.Zero, 5);

        MoveTo(5);
        MoveTo(4);
        _streamer.IsPlayerInArea(_player, area).ShouldBeTrue();
        _streamer.GetAreas(_player).ShouldBe([area]);
        _streamer.GetPlayers(area).ShouldBe([_player]);

        // Unlike items, areas have no margin.
        MoveTo(5.1f);
        MoveTo(6);

        _events.Names.ShouldBe(["OnPlayerEnterDynamicArea", "OnPlayerLeaveDynamicArea"]);
        _events.Events[0].Arguments.ShouldBe([_player.Entity, area.Entity]);
        _streamer.GetAreas(_player).ShouldBeEmpty();
    }

    [Fact]
    public void Destroying_an_area_or_disconnecting_should_not_raise_leave()
    {
        var destroyed = _streamer.CreateCircle(Vector2.Zero, 5);
        _streamer.CreateCircle(Vector2.Zero, 6);
        MoveTo(0);

        destroyed.Destroy();
        _streamer.RemovePlayer(_player);

        _events.Names.ShouldBe(["OnPlayerEnterDynamicArea", "OnPlayerEnterDynamicArea"]);
    }

    [Fact]
    public void Update_should_respect_virtual_world_and_interior()
    {
        var area = _streamer.CreateCircle(Vector2.Zero, 5, virtualWorld: 1, interior: 2);

        MoveTo(0);
        _streamer.IsPlayerInArea(_player, area).ShouldBeFalse();

        _player.VirtualWorld = 1;
        _player.Interior = 2;
        MoveTo(0);

        _streamer.IsPlayerInArea(_player, area).ShouldBeTrue();
    }

    [Fact]
    public void A_spectator_should_be_tested_at_the_player_position()
    {
        var area = _streamer.CreateCircle(Vector2.Zero, 5);
        _player.CurrentState = PlayerState.Spectating;
        _player.CameraPosition = Vector3.Zero;

        MoveTo(100);

        _streamer.IsPlayerInArea(_player, area).ShouldBeFalse();
    }

    [Fact]
    public void Hiding_an_area_from_a_player_inside_should_raise_leave()
    {
        var area = _streamer.CreateCircle(Vector2.Zero, 5);
        MoveTo(0);

        area.HideFor(_player);
        MoveTo(0);

        _events.Names.ShouldBe(["OnPlayerEnterDynamicArea", "OnPlayerLeaveDynamicArea"]);
    }

    [Fact]
    public void A_moved_area_should_be_tested_at_its_new_position()
    {
        var area = _streamer.CreateRectangle(new Vector2(-5, -5), new Vector2(5, 5));
        MoveTo(0);

        area.Position = new Vector3(100, 0, 0);
        MoveTo(0);
        area.Contains(new Vector3(104, 0, 0)).ShouldBeTrue();

        MoveTo(100);

        _events.Names.ShouldBe(["OnPlayerEnterDynamicArea", "OnPlayerLeaveDynamicArea", "OnPlayerEnterDynamicArea"]);
    }

    [Fact]
    public void An_attached_area_should_follow_its_target()
    {
        var target = _entities.AddPlayer(new Vector3(50, 0, 0));
        var area = _streamer.CreateCircle(Vector2.Zero, 5);
        area.AttachTo(target);
        MoveTo(50);

        target.Position = new Vector3(200, 0, 0);
        _streamer.Update();
        MoveTo(50);

        _events.Names.ShouldBe(["OnPlayerEnterDynamicArea", "OnPlayerLeaveDynamicArea"]);
    }

    [Fact]
    public void AddDynamicAreas_should_register_the_service_as_a_stream_layer()
    {
        using var provider = new ServiceCollection()
            .AddDynamicAreas()
            .AddDynamicAreas()
            .AddSingleton(_entities)
            .AddSingleton<IEventDispatcher>(_events)
            .BuildServiceProvider();

        provider.GetServices<IStreamLayer>().Single().ShouldBeSameAs(provider.GetRequiredService<IDynamicAreaService>());
    }
}
