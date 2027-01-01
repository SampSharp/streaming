using Microsoft.Extensions.Options;
using SampSharp.Entities.SAMP;

namespace SampSharp.Entities.Extensions.Streaming;

// A player is shown one checkpoint of a kind at a time, so the item itself serves as the handle.
internal abstract class CheckpointStreamer<TItem>(IOptions<StreamingOptions> options, IEventDispatcher eventDispatcher)
    : PlayerStreamLayer<TItem, TItem>(options.Value, eventDispatcher)
    where TItem : StreamedComponent
{
    protected override int MaxStreamed => 1;

    public TItem Add(IEntityManager entityManager, TItem item, int virtualWorld, int interior, EntityId parent)
    {
        return AddItem(entityManager, item, virtualWorld, interior, parent);
    }

    public TItem? Get(Player player)
    {
        return FindItem(player, static _ => true);
    }

    protected abstract void Show(Player player, TItem item);

    protected abstract void Hide(Player player);

    protected override TItem StreamIn(Player player, TItem item)
    {
        Show(player, item);
        return item;
    }

    protected override void StreamOut(Player player, TItem item, TItem handle)
    {
        if (player.IsComponentAlive)
        {
            Hide(player);
        }
    }

    protected override void OnItemChanged(TItem item, StreamedProperty property)
    {
        foreach (var (player, _) in GetViewers(item).ToArray())
        {
            Recreate(player, item);
        }
    }
}
