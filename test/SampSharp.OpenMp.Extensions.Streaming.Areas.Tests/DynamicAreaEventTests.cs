using System.Numerics;
using Microsoft.Extensions.Options;
using SampSharp.Entities.SAMP;

namespace SampSharp.Entities.Extensions.Streaming.Tests;

public class DynamicAreaEventTests
{
    [Fact]
    public void Handlers_should_receive_the_components()
    {
        var entities = TestWorld.CreateEntityManager();
        var handler = new Handler();
        var streamer = new DynamicAreaStreamer(entities, RealEvents.Create(entities, handler),
            Options.Create(new StreamingOptions()));
        var area = streamer.CreateCircle(Vector2.Zero, 5);
        var player = entities.AddPlayer();

        streamer.UpdatePlayer(player, StreamObserver.FromPlayer(player));
        player.Position = new Vector3(100, 0, 0);
        streamer.UpdatePlayer(player, StreamObserver.FromPlayer(player));

        handler.Log.ShouldBe([("enter", player, area), ("leave", player, area)]);
    }

    internal sealed class Handler : ISystem
    {
        public List<(string, Player, DynamicArea)> Log { get; } = [];

        [Event]
        public void OnPlayerEnterDynamicArea(Player player, DynamicArea area) => Log.Add(("enter", player, area));

        [Event]
        public void OnPlayerLeaveDynamicArea(Player player, DynamicArea area) => Log.Add(("leave", player, area));
    }
}
