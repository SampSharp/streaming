using System.Numerics;
using SampSharp.Entities.SAMP;

namespace SampSharp.Entities.Extensions.Streaming.Tests;

internal sealed class TestItem(Vector3 position, float streamDistance) : StreamedComponent(position, streamDistance),
    IStreamArea
{
    // As an area it is a sphere of the stream distance around it.
    public bool Contains(Vector3 point) => Vector3.Distance(point, Position) <= StreamDistance;

    public void Touch() => NotifyChanged(StreamedProperty.Appearance);
}

internal sealed class TestPlayerLayer(StreamingOptions options, IEventDispatcher? events = null)
    : PlayerStreamLayer<TestItem, string>(options, events ?? new FakeEventDispatcher())
{
    public int FreeSlots { get; set; } = int.MaxValue;
    public int Max { get; set; } = int.MaxValue;
    public List<string> Log { get; } = [];
    public Action<Player, TestItem>? StreamedInCallback { get; set; }
    public bool FailStreamIn { get; set; }
    public StreamIndex<TestItem> Items => Index;

    protected override int MaxStreamed => Max;

    protected override int GetFreeSlots(Player player) => FreeSlots;

    public TestItem Add(IEntityManager entityManager, float x, float distance = 100)
    {
        var item = new TestItem(new Vector3(x, 0, 0), distance);
        entityManager.AddComponent(EntityId.NewEntityId(), item);
        Index.Add(item);
        return item;
    }

    protected override string? StreamIn(Player player, TestItem item)
    {
        if (FailStreamIn)
        {
            return null;
        }

        Log.Add($"in {item.Position.X}");
        return "handle";
    }

    protected override void StreamOut(Player player, TestItem item, string handle)
    {
        Log.Add($"out {item.Position.X}");
    }

    protected override void OnStreamedIn(Player player, TestItem item)
    {
        base.OnStreamedIn(player, item);
        StreamedInCallback?.Invoke(player, item);
    }
}

internal sealed class TestGlobalLayer(StreamingOptions options) : GlobalStreamLayer<TestItem, string>(options, new FakeEventDispatcher())
{
    public int Max { get; set; } = int.MaxValue;
    public List<TestItem> Streamed { get; } = [];

    protected override int MaxStreamed => Max;

    public TestItem Add(IEntityManager entityManager, float x, float distance = 100)
    {
        var item = new TestItem(new Vector3(x, 0, 0), distance);
        entityManager.AddComponent(EntityId.NewEntityId(), item);
        Index.Add(item);
        return item;
    }

    protected override string StreamIn(TestItem item)
    {
        Streamed.Add(item);
        return "handle";
    }

    protected override void StreamOut(TestItem item, string handle)
    {
        Streamed.Remove(item);
    }
}
