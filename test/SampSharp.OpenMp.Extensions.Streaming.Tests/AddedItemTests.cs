using System.Numerics;
using Microsoft.Extensions.Options;

namespace SampSharp.Entities.Extensions.Streaming.Tests;

public class AddedItemTests
{
    private readonly IEntityManager _entities = TestWorld.CreateEntityManager();
    private readonly TestPlayerLayer _players;
    private readonly TestGlobalLayer _global;
    private readonly StreamingSystem _system;

    public AddedItemTests()
    {
        var options = new StreamingOptions();
        _players = new TestPlayerLayer(options);
        _global = new TestGlobalLayer(options);

        // Time stands still, so no player gets a turn of the update interval.
        _system = new StreamingSystem(_entities, [_players, _global], Options.Create(options), new FakeTimeProvider());
    }

    [Fact]
    public void Tick_should_stream_in_an_added_item_right_away()
    {
        _entities.AddPlayer();
        _system.Tick();

        _players.Add(_entities, 0);
        _global.Add(_entities, 0);
        _system.Tick();

        _players.Log.ShouldBe(["in 0"]);
        _global.Streamed.Count.ShouldBe(1);
    }

    [Fact]
    public void Tick_should_not_update_players_which_are_far_from_the_added_items()
    {
        var player = _entities.AddPlayer();
        var existing = _players.Add(_entities, 0);
        _system.Tick();

        // Something else changed, which only an update of the player would see.
        existing.VirtualWorld = 1;
        _players.Add(_entities, 2000);
        _system.Tick();

        _players.IsStreamedIn(player, existing).ShouldBeTrue();
    }

    [Fact]
    public void Tick_should_apply_what_changes_right_after_adding()
    {
        var player = _entities.AddPlayer();

        _players.Add(_entities, 0).HideFor(player);
        _players.Add(_entities, 2000).Position = new Vector3(1, 0, 0);
        _system.Tick();

        _players.Log.ShouldBe(["in 1"]);
    }

    [Fact]
    public void Tick_should_skip_an_item_which_is_destroyed_right_after_adding()
    {
        _entities.AddPlayer();

        _entities.Destroy(_players.Add(_entities, 0).Entity);
        _system.Tick();

        _players.Log.ShouldBeEmpty();
    }

    [Fact]
    public void Tick_should_apply_a_change_of_visibility_right_away()
    {
        var player = _entities.AddPlayer();
        var item = _players.Add(_entities, 0);
        var shared = _global.Add(_entities, 0);
        _system.Tick();

        item.HideFor(player);
        shared.IsEnabled = false;
        _system.Tick();

        _players.IsStreamedIn(player, item).ShouldBeFalse();
        _global.Streamed.ShouldBeEmpty();

        item.ShowFor(player);
        shared.IsEnabled = true;
        _system.Tick();

        _players.IsStreamedIn(player, item).ShouldBeTrue();
        _global.Streamed.ShouldBe([shared]);
    }

    [Fact]
    public void Tick_should_not_stream_to_players_which_cannot_be_streamed_to()
    {
        _entities.AddPlayer().Npc = true;

        _players.Add(_entities, 0);
        _global.Add(_entities, 0);
        _system.Tick();

        _players.Log.ShouldBeEmpty();
        _global.Streamed.ShouldBeEmpty();
    }
}
