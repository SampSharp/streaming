# SampSharp.OpenMp.Extensions.Streaming.Areas

Areas (circle, sphere, cylinder, rectangle, cuboid, polygon) with enter and leave events.

```cs
context.UseEntities().UseDynamicAreas();

var bank = areas.CreateSphere(new Vector3(0, 0, 3), 10);

[Event]
public void OnPlayerEnterDynamicArea(Player player, DynamicArea area) { }
```

Areas are visible to every player by default; use `HideForAll`, `ShowFor` and `HideFor` to choose who triggers them.
