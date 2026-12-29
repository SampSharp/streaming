# SampSharp.OpenMp.Extensions.Streaming

The base of the SampSharp streaming extensions: a loose quadtree, distance and limit based stream-in and stream-out, and
the system which updates players over the server ticks.

You usually don't reference this package directly, but one of `.Objects`, `.Actors` or `.Areas`.

To stream another type of item, derive a component from `StreamedComponent`, derive a layer from
`PlayerStreamLayer<TItem, THandle>` (one instance per player) or `GlobalStreamLayer<TItem, THandle>` (one instance for
all players) and register it with `services.AddStreamLayer<TLayer>()`.

The base raises `OnDynamicStreamIn(StreamedComponent, Player)` and `OnDynamicStreamOut(StreamedComponent, Player)`, and
`StreamedComponent` decides per player who sees an item (`ShowFor`, `HideFor`, `ShowForAll`, `HideForAll`).
