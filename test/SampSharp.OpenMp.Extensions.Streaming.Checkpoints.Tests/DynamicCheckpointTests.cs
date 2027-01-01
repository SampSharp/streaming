using System.Numerics;
using Microsoft.Extensions.DependencyInjection;
using SampSharp.Entities.SAMP;

namespace SampSharp.Entities.Extensions.Streaming.Tests;

public class DynamicCheckpointTests
{
    private readonly IEntityManager _entities = TestWorld.CreateEntityManager();
    private readonly FakeEventDispatcher _events = new();
    private readonly CheckpointPlayer _player = new();
    private readonly ServiceProvider _provider;
    private readonly IDynamicCheckpointService _service;

    public DynamicCheckpointTests()
    {
        _entities.AddComponent(EntityId.NewEntityId(), _player);
        _provider = new ServiceCollection()
            .AddDynamicCheckpoints()
            .AddSingleton(_entities)
            .AddSingleton<IEventDispatcher>(_events)
            .BuildServiceProvider();
        _service = _provider.GetRequiredService<IDynamicCheckpointService>();
    }

    private void Update()
    {
        foreach (var layer in _provider.GetServices<IStreamLayer>())
        {
            layer.UpdatePlayer(_player, StreamObserver.FromPlayer(_player));
        }
    }

    [Fact]
    public void A_player_should_have_the_nearest_checkpoint_only()
    {
        var first = _service.CreateCheckpoint(new Vector3(10, 0, 0), 2);
        var second = _service.CreateCheckpoint(new Vector3(100, 0, 0), 3);

        Update();

        _service.GetCheckpoint(_player).ShouldBe(first);
        _player.Checkpoint.ShouldBe(2);

        _player.Position = new Vector3(100, 0, 0);
        Update();

        _service.GetCheckpoint(_player).ShouldBe(second);
        _player.Checkpoint.ShouldBe(3);
    }

    [Fact]
    public void Destroying_the_checkpoint_should_disable_it()
    {
        var checkpoint = _service.CreateCheckpoint(Vector3.Zero, 2);
        Update();

        _entities.Destroy(checkpoint.Entity);

        _player.Checkpoint.ShouldBeNull();
    }

    [Fact]
    public void Entering_should_raise_the_event_of_the_dynamic_checkpoint()
    {
        var checkpoint = _service.CreateRaceCheckpoint(CheckpointType.Normal, Vector3.Zero, Vector3.One, 2);
        Update();

        new DynamicCheckpointSystem(_service, _events).OnPlayerEnterRaceCheckpoint(_player);
        new DynamicCheckpointSystem(_service, _events).OnPlayerEnterCheckpoint(_player);

        _events.Events[^1].Name.ShouldBe("OnPlayerEnterDynamicRaceCheckpoint");
        _events.Events[^1].Arguments.ShouldBe([_player.Entity, checkpoint.Entity]);
    }

    private sealed class CheckpointPlayer : TestPlayer
    {
        public float? Checkpoint { get; private set; }
        public float? RaceCheckpoint { get; private set; }

        public override void SetCheckpoint(Vector3 point, float size) => Checkpoint = size;

        public override void DisableCheckpoint() => Checkpoint = null;

        public override void SetRaceCheckpoint(CheckpointType type, Vector3 point, Vector3 nextPosition, float size) =>
            RaceCheckpoint = size;

        public override void DisableRaceCheckpoint() => RaceCheckpoint = null;
    }
}
