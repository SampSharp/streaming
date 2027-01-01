using System.Numerics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Moq;
using SampSharp.Entities.SAMP;

namespace SampSharp.Entities.Extensions.Streaming.Tests;

public class DynamicPickupStreamerTests
{
    private readonly IEntityManager _entities = TestWorld.CreateEntityManager();
    private readonly FakeEventDispatcher _events = new();
    private readonly Capacity _capacity = new();
    private readonly List<FakePickup> _created = [];
    private readonly DynamicPickupStreamer _streamer;
    private readonly TestPlayer _player;

    public DynamicPickupStreamerTests()
    {
        var world = new Mock<IWorldService>();
        world.Setup(x => x.CreatePickup(It.IsAny<int>(), It.IsAny<PickupType>(), It.IsAny<Vector3>(), It.IsAny<int>(),
            It.IsAny<EntityId>())).Returns(() =>
        {
            var pickup = new FakePickup();
            _entities.AddComponent(EntityId.NewEntityId(), pickup);
            _created.Add(pickup);
            return pickup;
        });

        _streamer = new DynamicPickupStreamer(_entities, world.Object, _events, Options.Create(new StreamingOptions()),
            Options.Create(new DynamicPickupOptions()), _capacity);
        _player = _entities.AddPlayer();
    }

    private void Update(params TestPlayer[] players)
    {
        foreach (var player in players)
        {
            _streamer.UpdatePlayer(player, StreamObserver.FromPlayer(player));
        }

        _streamer.Update();
    }

    private DynamicPickup Create()
    {
        return _streamer.CreatePickup(1274, PickupType.ShowTillPickedUp, Vector3.Zero);
    }

    [Fact]
    public void A_pickup_should_exist_once_and_be_hidden_from_players_which_may_not_see_it()
    {
        var item = Create();
        item.HideFor(_player);
        var other = _entities.AddPlayer();

        Update(_player, other);

        var pickup = _created.ShouldHaveSingleItem();
        pickup.Hidden.ShouldBe([_player]);
        _events.Names.ShouldBe(["OnDynamicStreamIn"]);
        _events.Events[0].Arguments.ShouldBe([item.Entity, other.Entity]);

        item.ShowFor(_player);
        Update(_player, other);

        pickup.Hidden.ShouldBeEmpty();
        _events.Events.Count.ShouldBe(2);
    }

    [Fact]
    public void Leaving_should_raise_stream_out_also_when_the_pickup_is_destroyed_for_it()
    {
        var item = Create();
        Update(_player);

        _player.Position = new Vector3(1000, 0, 0);
        Update(_player);

        _events.Names.ShouldBe(["OnDynamicStreamIn", "OnDynamicStreamOut"]);
        _events.Events[^1].Arguments.ShouldBe([item.Entity, _player.Entity]);
        _streamer.GetPickup(item).ShouldBeNull();
    }

    [Fact]
    public void A_pickup_should_not_be_created_while_the_pool_is_full()
    {
        Create();
        _capacity.FreeSlots = 0;

        Update(_player);

        _created.ShouldBeEmpty();
    }

    [Fact]
    public void A_pickup_of_several_virtual_worlds_should_be_hidden_in_the_others()
    {
        var item = Create();
        item.SetVirtualWorlds(1, 2);
        _player.VirtualWorld = 2;
        var other = _entities.AddPlayer();

        Update(_player, other);

        var pickup = _created.ShouldHaveSingleItem();
        pickup.Hidden.ShouldBe([other]);
    }

    [Fact]
    public void Picking_up_should_raise_the_event_of_the_dynamic_pickup()
    {
        var item = Create();
        Update(_player);

        _streamer.OnPickUp(_player, _created[0]);

        _events.Events[^1].Name.ShouldBe("OnPlayerPickUpDynamicPickup");
        _events.Events[^1].Arguments.ShouldBe([_player.Entity, item.Entity]);
    }

    [Fact]
    public void AddDynamicPickups_should_register_the_service_and_the_system_once()
    {
        var services = new ServiceCollection().AddDynamicPickups().AddDynamicPickups();

        services.Count(x => x.ServiceType == typeof(DynamicPickupSystem)).ShouldBe(1);

        using var provider = services
            .AddSingleton(_entities)
            .AddSingleton(Mock.Of<IWorldService>())
            .AddSingleton<IEventDispatcher>(_events)
            .AddSingleton<IPickupCapacity>(_capacity)
            .BuildServiceProvider();

        // The first registration of the capacity wins, so the streamer is only compared by type.
        provider.GetServices<IStreamLayer>().Count().ShouldBe(1);
    }

    private sealed class Capacity : IPickupCapacity
    {
        public int FreeSlots { get; set; } = int.MaxValue;
    }

    private sealed class FakePickup() : Pickup(default, default)
    {
        public HashSet<Player> Hidden { get; } = [];

        public override Vector3 Position { get; set; }
        public override int VirtualWorld { get; set; }

        public override void SetHiddenForPlayer(Player player, bool hidden)
        {
            if (hidden)
            {
                Hidden.Add(player);
            }
            else
            {
                Hidden.Remove(player);
            }
        }

        protected override void OnDestroyComponent()
        {
        }
    }
}
