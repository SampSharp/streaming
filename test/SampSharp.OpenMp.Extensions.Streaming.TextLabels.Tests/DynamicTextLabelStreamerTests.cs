using System.Numerics;
using Microsoft.Extensions.Options;
using Moq;
using SampSharp.Entities.SAMP;

namespace SampSharp.Entities.Extensions.Streaming.Tests;

public class DynamicTextLabelStreamerTests
{
    private readonly IEntityManager _entities = TestWorld.CreateEntityManager();
    private readonly Capacity _capacity = new();
    private readonly List<FakeLabel> _created = [];
    private readonly DynamicTextLabelStreamer _streamer;
    private readonly TestPlayer _player;

    public DynamicTextLabelStreamerTests()
    {
        var world = new Mock<IWorldService>();
        world.Setup(x => x.CreatePlayerTextLabel(It.IsAny<Player>(), It.IsAny<string>(), It.IsAny<Color>(), It.IsAny<Vector3>(),
            It.IsAny<float>(), It.IsAny<bool>(), It.IsAny<EntityId>())).Returns((Player _, string text, Color _, Vector3 _,
            float _, bool _, EntityId _) =>
        {
            var label = new FakeLabel { Shown = text };
            _entities.AddComponent(EntityId.NewEntityId(), label);
            _created.Add(label);
            return label;
        });

        _streamer = new DynamicTextLabelStreamer(_entities, world.Object, new FakeEventDispatcher(),
            Options.Create(new StreamingOptions()), Options.Create(new DynamicTextLabelOptions()), _capacity);
        _player = _entities.AddPlayer();
    }

    private void Update()
    {
        _streamer.UpdatePlayer(_player, StreamObserver.FromPlayer(_player));
    }

    [Fact]
    public void A_label_should_be_created_within_its_draw_distance()
    {
        var item = _streamer.CreateTextLabel("hi", default, new Vector3(30, 0, 0), 20);

        Update();
        _created.ShouldBeEmpty();

        _player.Position = new Vector3(20, 0, 0);
        Update();

        _streamer.GetPlayerTextLabel(_player, item).ShouldBeSameAs(_created[0]);
    }

    [Fact]
    public void A_new_text_should_be_shown_on_the_existing_label()
    {
        var item = _streamer.CreateTextLabel("hi", default, Vector3.Zero, 20);
        Update();

        item.Text = "bye";

        _created.ShouldHaveSingleItem().Shown.ShouldBe("bye");
    }

    [Fact]
    public void A_label_should_not_be_created_while_the_pool_is_full()
    {
        _streamer.CreateTextLabel("hi", default, Vector3.Zero, 20);
        _capacity.FreeSlots = 0;

        Update();

        _created.ShouldBeEmpty();
    }

    private sealed class Capacity : ITextLabelCapacity
    {
        public int FreeSlots { get; set; } = int.MaxValue;

        public int GetFreeSlots(Player player) => FreeSlots;
    }

    private sealed class FakeLabel() : PlayerTextLabel(null!, default, default)
    {
        public string Shown { get; set; } = "";

        public override void SetColorAndText(Color color, string text) => Shown = text;

        protected override void OnDestroyComponent()
        {
        }
    }
}
