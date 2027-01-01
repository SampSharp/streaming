using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SampSharp.Entities.SAMP;

namespace SampSharp.Entities.Extensions.Streaming.Tests;

public class StreamingSystemTests
{
    private readonly IEntityManager _entities = TestWorld.CreateEntityManager();
    private readonly FakeTimeProvider _time = new();
    private readonly RecordingLayer _layer = new();

    private StreamingSystem CreateSystem()
    {
        var options = new StreamingOptions { UpdateInterval = TimeSpan.FromMilliseconds(100) };
        return new StreamingSystem(_entities, [_layer], Options.Create(options), _time);
    }

    private void Tick(StreamingSystem system, int milliseconds)
    {
        _time.Advance(TimeSpan.FromMilliseconds(milliseconds));
        system.Tick();
    }

    [Fact]
    public void Tick_should_spread_players_over_the_interval()
    {
        for (var i = 0; i < 4; i++)
        {
            _entities.AddPlayer();
        }

        var system = CreateSystem();
        Tick(system, 0);

        Tick(system, 25);
        _layer.Updated.Count.ShouldBe(1);
        Tick(system, 25);
        _layer.Updated.Count.ShouldBe(2);
        _layer.Updates.ShouldBe(0);
        Tick(system, 50);
        _layer.Updated.Distinct().Count().ShouldBe(4);
        _layer.Updates.ShouldBe(1);
    }

    [Fact]
    public void Tick_should_update_layers_without_players()
    {
        var system = CreateSystem();
        Tick(system, 0);

        Tick(system, 100);
        Tick(system, 100);

        _layer.Updates.ShouldBe(2);
    }

    [Fact]
    public void Update_should_remove_players_which_cannot_be_streamed_to()
    {
        var connecting = _entities.AddPlayer();
        connecting.CurrentState = PlayerState.None;
        var npc = _entities.AddPlayer();
        npc.Npc = true;
        var system = CreateSystem();

        system.Update(connecting);
        system.Update(npc);

        _layer.Updated.ShouldBeEmpty();
        _layer.Removed.ShouldBe([connecting, npc]);
    }

    [Fact]
    public void OnPlayerDisconnect_should_not_update_the_player_again()
    {
        var first = _entities.AddPlayer();
        var second = _entities.AddPlayer();
        var system = CreateSystem();
        Tick(system, 0);

        system.OnPlayerDisconnect(second, default);
        Tick(system, 100);

        _layer.Updated.ShouldBe([first]);
        _layer.Removed.ShouldBe([second]);
        _layer.Forgotten.ShouldBe([second]);
    }

    [Fact]
    public void AddStreaming_should_add_the_system_and_each_layer_once()
    {
        var services = new ServiceCollection()
            .AddStreaming()
            .AddStreamLayer<RecordingLayer>()
            .AddStreamLayer<RecordingLayer>()
            .AddStreaming(o => o.StreamOutMargin = 1);

        services.Count(x => x.ServiceType == typeof(StreamingSystem)).ShouldBe(1);
        services.Count(x => x.ServiceType == typeof(IStreamLayer)).ShouldBe(1);

        using var provider = services.AddSingleton(_entities).BuildServiceProvider();
        provider.GetRequiredService<IStreamingService>().ShouldBeSameAs(provider.GetRequiredService<StreamingSystem>());
        provider.GetRequiredService<IOptions<StreamingOptions>>().Value.StreamOutMargin.ShouldBe(1);
    }

    [Fact]
    public void Events_of_SampSharp_should_reach_the_system()
    {
        var player = _entities.AddPlayer();
        var system = CreateSystem();
        var events = RealEvents.Create(_entities, system);

        events.Invoke("OnPlayerInteriorChange", player.Entity, 1u, 0u);
        events.Invoke("OnPlayerDisconnect", player.Entity, SampSharp.OpenMp.Core.Api.PeerDisconnectReason.Quit);

        _layer.Updated.ShouldBe([player]);
        _layer.Removed.ShouldBe([player]);
    }

    private sealed class RecordingLayer : IStreamLayer
    {
        public List<Player> Updated { get; } = [];
        public List<Player> Removed { get; } = [];
        public int Updates { get; private set; }

        public void UpdatePlayer(Player player, in StreamObserver observer) => Updated.Add(player);

        public void RemovePlayer(Player player) => Removed.Add(player);

        public List<Player> Forgotten { get; } = [];

        public void ForgetPlayer(Player player) => Forgotten.Add(player);

        public void Update() => Updates++;
    }
}
