using System.Numerics;
using Microsoft.Extensions.Options;
using SampSharp.Entities.SAMP;

namespace SampSharp.Entities.Extensions.Streaming.Tests;

public class DynamicMapIconStreamerTests
{
    private readonly IEntityManager _entities = TestWorld.CreateEntityManager();
    private readonly IconPlayer _player = new();
    private readonly DynamicMapIconStreamer _streamer;

    public DynamicMapIconStreamerTests()
    {
        _entities.AddComponent(EntityId.NewEntityId(), _player);
        _streamer = new DynamicMapIconStreamer(_entities, new FakeEventDispatcher(), Options.Create(new StreamingOptions()),
            Options.Create(new DynamicMapIconOptions { FirstIconId = 50, IconCount = 2 }));
    }

    private void Update()
    {
        _streamer.UpdatePlayer(_player, StreamObserver.FromPlayer(_player));
    }

    [Fact]
    public void Icons_should_use_the_configured_slots_and_free_them_again()
    {
        var first = _streamer.CreateMapIcon(new Vector3(1, 0, 0), default);
        _streamer.CreateMapIcon(new Vector3(2, 0, 0), default);
        _streamer.CreateMapIcon(new Vector3(3, 0, 0), default);

        Update();

        _player.Icons.Keys.Order().ShouldBe([50, 51]);

        _entities.Destroy(first.Entity);
        Update();

        _player.Icons.Keys.Order().ShouldBe([50, 51]);
        _player.Icons.Values.Select(x => x.X).Order().ShouldBe([2, 3]);
    }

    [Fact]
    public void A_change_should_update_the_icon_in_its_slot()
    {
        var icon = _streamer.CreateMapIcon(Vector3.Zero, default);
        Update();

        icon.Position = new Vector3(5, 0, 0);

        _player.Icons.ShouldHaveSingleItem().Value.X.ShouldBe(5);
    }

    private sealed class IconPlayer : TestPlayer
    {
        public Dictionary<int, Vector3> Icons { get; } = [];

        public override void SetMapIcon(int iconId, Vector3 position, MapIcon type, Color color, MapIconType style) =>
            Icons[iconId] = position;

        public override void RemoveMapIcon(int iconId) => Icons.Remove(iconId);
    }
}
