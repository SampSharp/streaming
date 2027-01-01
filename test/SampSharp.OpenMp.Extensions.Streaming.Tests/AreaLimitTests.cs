using System.Numerics;
using SampSharp.Entities.SAMP;

namespace SampSharp.Entities.Extensions.Streaming.Tests;

public class AreaLimitTests
{
    private readonly IEntityManager _entities = TestWorld.CreateEntityManager();
    private readonly TestPlayerLayer _layer = new(new StreamingOptions());

    [Fact]
    public void An_item_should_only_be_streamed_to_players_in_its_area()
    {
        var player = _entities.AddPlayer();
        var item = _layer.Add(_entities, 0);
        item.Area = new Box(5);
        Refresh(player);

        player.Position = new Vector3(10, 0, 0);
        Refresh(player);
        item.Area = null;
        Refresh(player);

        _layer.Log.ShouldBe(["in 0", "out 0", "in 0"]);
    }

    [Fact]
    public void Moving_the_area_should_be_noticed_by_a_player_which_stands_still()
    {
        var player = _entities.AddPlayer();
        var area = _layer.Add(_entities, 500, 10);
        var item = _layer.Add(_entities, 1);
        item.Area = area;
        Refresh(player);
        _layer.IsStreamedIn(player, item).ShouldBeFalse();

        area.Position = Vector3.Zero;
        Refresh(player);
        _layer.IsStreamedIn(player, item).ShouldBeTrue();

        area.Position = new Vector3(500, 0, 0);
        Refresh(player);
        _layer.IsStreamedIn(player, item).ShouldBeFalse();
    }

    [Fact]
    public void Nobody_should_get_an_item_of_which_the_area_is_destroyed()
    {
        var player = _entities.AddPlayer();
        var area = _layer.Add(_entities, 0, 10);
        var item = _layer.Add(_entities, 1);
        item.Area = area;
        Refresh(player);
        _layer.IsStreamedIn(player, item).ShouldBeTrue();

        _entities.Destroy(area.Entity);
        Refresh(player);

        _layer.IsStreamedIn(player, item).ShouldBeFalse();
    }

    private void Refresh(Player player)
    {
        _layer.RefreshPlayer(player, StreamObserver.FromPlayer(player));
    }

    private sealed class Box(float half) : IStreamArea
    {
        public bool Contains(Vector3 point) => MathF.Abs(point.X) <= half;
    }
}
