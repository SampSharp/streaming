# Changelog

## 0.1.0 (unreleased)

First version.

- Streaming by distance, limit and priority, with a quadtree. Updates are spread over the server ticks.
- Dynamic objects, actors, areas, pickups, 3D text labels, checkpoints, race checkpoints and map icons, each an entity.
- Visibility per player, including players which connect later.
- Stream events, area enter and leave events checked on every player update, and the events of the streamed items.
- Attachments, movable areas, moving objects, and editing, selecting and shooting of dynamic objects.
- Full pools are handled, creations per update are limited and fast players stream ahead.
- Players which stand still are skipped while nothing changes near them.
- New items and changes of visibility are applied on the next server tick, without waiting for the update interval.
- `IsFilterPolled` and `RefreshFilter()` for filters of which you know when the outcome changes.
- Items can be limited to the players in an area.
- Items can be in several virtual worlds and interiors.
- Actors and pickups are collected over the ticks, and not again while a player stands still and nothing changes.
