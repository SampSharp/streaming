using System.Numerics;

namespace SampSharp.Entities.Extensions.Streaming.Tests;

public class StreamLimitTests
{
    private readonly IEntityManager _entities = TestWorld.CreateEntityManager();
    private readonly TestPlayer _player;

    public StreamLimitTests()
    {
        _player = _entities.AddPlayer();
    }

    private TestPlayerLayer CreateLayer(StreamingOptions? options = null)
    {
        return new TestPlayerLayer(options ?? new StreamingOptions());
    }

    private void Update(TestPlayerLayer layer)
    {
        layer.UpdatePlayer(_player, StreamObserver.FromPlayer(_player, TimeSpan.FromSeconds(1)));
    }

    [Fact]
    public void Nothing_should_stream_in_while_there_is_no_free_slot()
    {
        var layer = CreateLayer();
        var item = layer.Add(_entities, 0);
        layer.FreeSlots = 0;

        Update(layer);
        layer.IsStreamedIn(_player, item).ShouldBeFalse();

        layer.FreeSlots = 1;
        Update(layer);
        layer.IsStreamedIn(_player, item).ShouldBeTrue();
    }

    [Fact]
    public void An_update_should_create_a_limited_number_of_items_nearest_first()
    {
        var layer = CreateLayer(new StreamingOptions { MaxStreamInsPerUpdate = 2 });
        var far = layer.Add(_entities, 30);
        var near = layer.Add(_entities, 10);
        var middle = layer.Add(_entities, 20);

        Update(layer);

        layer.IsStreamedIn(_player, near).ShouldBeTrue();
        layer.IsStreamedIn(_player, middle).ShouldBeTrue();
        layer.IsStreamedIn(_player, far).ShouldBeFalse();

        Update(layer);

        layer.IsStreamedIn(_player, far).ShouldBeTrue();
    }

    [Fact]
    public void SetMaxStreamed_should_override_the_limit_of_one_player_until_it_disconnects()
    {
        var layer = CreateLayer();
        var near = layer.Add(_entities, 10);
        var far = layer.Add(_entities, 20);

        layer.SetMaxStreamed(_player, 1);
        Update(layer);

        layer.IsStreamedIn(_player, near).ShouldBeTrue();
        layer.IsStreamedIn(_player, far).ShouldBeFalse();

        var other = _entities.AddPlayer();
        layer.UpdatePlayer(other, StreamObserver.FromPlayer(other));
        layer.IsStreamedIn(other, far).ShouldBeTrue();

        layer.ForgetPlayer(_player);
        layer.GetMaxStreamed(_player).ShouldBe(int.MaxValue);
    }

    [Fact]
    public void A_fast_player_should_get_items_ahead_earlier()
    {
        var layer = CreateLayer();
        var ahead = layer.Add(_entities, 0, distance: 100);
        ahead.Position = new Vector3(180, 0, 0);

        Update(layer);
        layer.IsStreamedIn(_player, ahead).ShouldBeFalse();

        // 100 units per second.
        _player.Velocity = new Vector3(2, 0, 0);
        Update(layer);
        layer.IsStreamedIn(_player, ahead).ShouldBeTrue();
    }

    [Fact]
    public void The_prediction_should_not_trust_an_absurd_velocity()
    {
        _player.Velocity = new Vector3(float.MaxValue, float.MaxValue, 0);
        StreamObserver.FromPlayer(_player, TimeSpan.FromSeconds(1)).LookAhead.ShouldBe(Vector3.Zero);

        _player.Velocity = new Vector3(1000, 0, 0);
        StreamObserver.FromPlayer(_player, TimeSpan.FromSeconds(1)).LookAhead.Length().ShouldBe(150, 0.01f);
    }
}
