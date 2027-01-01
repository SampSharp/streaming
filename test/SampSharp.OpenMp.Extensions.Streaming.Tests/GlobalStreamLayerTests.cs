using System.Numerics;

namespace SampSharp.Entities.Extensions.Streaming.Tests;

public class GlobalStreamLayerTests
{
    private readonly IEntityManager _entities = TestWorld.CreateEntityManager();
    private readonly TestGlobalLayer _layer = new(new StreamingOptions { StreamOutMargin = 10 });

    private void Update(params TestPlayer[] players)
    {
        foreach (var player in players)
        {
            _layer.UpdatePlayer(player, StreamObserver.FromPlayer(player));
        }

        _layer.Update();
    }

    [Fact]
    public void Update_should_keep_an_item_while_any_player_is_near()
    {
        var first = _entities.AddPlayer();
        var second = _entities.AddPlayer();
        var item = _layer.Add(_entities, 0);
        Update(first, second);
        _layer.Streamed.ShouldBe([item]);

        first.Position = new Vector3(1000, 0, 0);
        Update(first, second);
        _layer.Streamed.ShouldBe([item]);

        _layer.RemovePlayer(second);
        _layer.Update();
        _layer.Streamed.ShouldBeEmpty();
    }

    [Fact]
    public void Update_should_choose_the_items_nearest_to_any_player()
    {
        _layer.Max = 2;
        var first = _entities.AddPlayer();
        var second = _entities.AddPlayer(new Vector3(1000, 0, 0));
        var nearFirst = _layer.Add(_entities, 5);
        _layer.Add(_entities, 50);
        var nearSecond = _layer.Add(_entities, 1001);

        Update(first, second);

        _layer.Streamed.ShouldBe([nearFirst, nearSecond], ignoreOrder: true);
    }

    [Fact]
    public void Destroying_an_item_should_stream_it_out()
    {
        var item = _layer.Add(_entities, 0);
        Update(_entities.AddPlayer());

        item.Destroy();

        _layer.Streamed.ShouldBeEmpty();
    }
}
