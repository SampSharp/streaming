# SampSharp streaming extensions

Streaming for [SampSharp](https://github.com/ikkentim/SampSharp) game modes on open.mp, written in C#. It does not use
the streamer plugin. Define more objects and actors than the game allows: players only get what is near them.

| Package | Contents |
|---|---|
| `SampSharp.OpenMp.Extensions.Streaming` | Quadtree, stream-in and stream-out by distance, limit and priority, update scheduling |
| `SampSharp.OpenMp.Extensions.Streaming.Objects` | Dynamic objects (per player), with materials and movement |
| `SampSharp.OpenMp.Extensions.Streaming.Actors` | Dynamic actors (shared by all players) |
| `SampSharp.OpenMp.Extensions.Streaming.Areas` | Areas with enter and leave events |
| `SampSharp.OpenMp.Extensions.Streaming.Pickups` | Dynamic pickups (shared, hidden per player) |
| `SampSharp.OpenMp.Extensions.Streaming.TextLabels` | Dynamic 3D text labels (per player) |
| `SampSharp.OpenMp.Extensions.Streaming.Checkpoints` | Dynamic checkpoints and race checkpoints |
| `SampSharp.OpenMp.Extensions.Streaming.MapIcons` | Dynamic map icons |

```cs
public void Initialize(IStartupContext context)
{
    context.UseEntities()
        .UseDynamicObjects()
        .UseDynamicActors()
        .UseDynamicAreas()
        .UseDynamicPickups()
        .UseDynamicTextLabels()
        .UseDynamicCheckpoints()
        .UseDynamicMapIcons();
}
```

Every streamed item is a component on its own entity, so it takes components, parents and `Destroy()` like any other.

## How streaming works

- Every player is updated once per `StreamingOptions.UpdateInterval` (200 ms), spread over the server ticks. Areas are also
  checked on every update which a player sends.
  `IStreamingService.Update(player)` updates one immediately, for example after a teleport.
- A player which stands still is skipped while nothing changes near it, and updated anyway every
  `StreamingOptions.IdleUpdateInterval` (2 s). Players near items with a polled `Filter` are never skipped.
- An item is in range within its `StreamDistance` in the same virtual world and interior (-1 is every one). Once
  streamed in, it stays until it is `StreamOutMargin` further away.
- When more is in range than the limit (`MaxStreamedPerPlayer`, `MaxStreamed`), a higher `Priority` wins, then the
  shortest distance. `Filter` excludes items per player.
- `SetVirtualWorlds(1, 2)` and `SetInteriors(0, 3)` put one item in several. Actors have one virtual world.
- Spectating players stream around their camera; areas are tested at the player position.

## Who sees an item

Every item is visible to every player by default, including players which connect later. `HideForAll()` with
`ShowFor(player)` shows one to chosen players, `HideFor(player)` excludes one player and `ShowForAll()` resets this. A
change applies on the next server tick. `Filter` adds a condition of your own. It is asked on every update; with
`IsFilterPolled = false` it is only asked again after `RefreshFilter()`, or every `IdleUpdateInterval`, which is cheaper.

open.mp has actors only for all players at once, so for a dynamic actor the streamer stops the message which shows it
to a player who may not see it. open.mp still counts that actor as streamed in for the player, including for its limit
of actors per player, and `Actor.IsStreamedIn` is true for it. The server also only shows an actor within its own
stream radius, whatever the stream distance of the dynamic actor is.

## Items in an area

Set `Area` to only stream an item to players inside it, such as the furniture of a building which would otherwise be
seen through its walls. Any dynamic area does, and one area can be used for many items.

```cs
var house = areas.CreateCuboid(new Vector3(0, 0, 0), new Vector3(20, 15, 6));
objects.CreateObject(2180, new Vector3(5, 5, 1), Vector3.Zero).Area = house;
```

## Limits

- When the object or actor pool of the server is full, nothing more is streamed in until there is room.
- A layer creates at most `StreamingOptions.MaxStreamInsPerUpdate` items in one update of a player (100 by default),
  highest priority and nearest first.
- The position of a moving player is predicted `StreamingOptions.LookAhead` ahead (500 ms by default), so items in front
  of a fast vehicle appear earlier.
- `IDynamicObjectService.SetMaxStreamed(player, max)` overrides the maximum number of objects of one player.


## Attachments

Every item has `AttachTo(player | vehicle | streamed item, offset)` and `Detach()`. Objects (also with a rotation) and text
labels are attached in the client too, so they move smoothly. Other items are moved by the server once per update, with
an offset in world axes. Changing the position detaches an item, and an item stays where its destroyed target was.


## Events

`OnDynamicStreamIn(item, Player)` and `OnDynamicStreamOut(item, Player)` are raised for every item except an area. Ask for
`StreamedComponent` to receive all of them, or for `DynamicObject` or `DynamicActor` to receive one type. Areas raise
`OnPlayerEnterDynamicArea` and `OnPlayerLeaveDynamicArea` instead. Destroying an item or a player disconnecting raises
neither.

## Testing your game mode

The services, such as `IDynamicObjectStreamer`, are interfaces, and the streamed components have virtual members, so
a mocking library or a type of your own can stand in for them:

```csharp
var area = new Mock<DynamicCircle>();
area.Setup(x => x.Contains(position)).Returns(true);
```

A component which you create this way is not streamed.

## Test mode

Join `127.0.0.1:7777` after starting the server, then type `/scenarios`.

```
dotnet run --project test/TestMode.Streaming
```

Add `-p:OpenMpPort=7778` when the port is taken.

## Building

.NET SDK 10 or later. `build.cmd` (Windows) and `build.sh` (Linux) take `build`, `test`, `publish` and `clean`.

## Releasing

Pushing a tag such as `0.1.0` publishes the packages to NuGet with Trusted Publishing and drafts a GitHub release.
