# SampSharp.OpenMp.Extensions.Streaming.Areas

Areas (circle, sphere, cylinder, rectangle, cuboid, polygon) with enter and leave events.

```cs
context.UseEntities().UseDynamicAreas();

var bank = areas.CreateSphere(new Vector3(0, 0, 3), 10);

[Event]
public void OnPlayerEnterDynamicArea(Player player, DynamicArea area) { }
```

Entering and leaving is checked on every update which a player sends, for the areas near the player. A change of an
area, or of what a player may see, is applied within `StreamingOptions.UpdateInterval`.

Areas are visible to every player by default; use `HideForAll`, `ShowFor` and `HideFor` to choose who triggers them.

Areas can be moved with `Position` or `AttachTo`; a height range moves along. `Min`, `Max`, `MinZ`, `MaxZ` and `Points`
are the coordinates the area was created with; add `Offset` for where they are now.
