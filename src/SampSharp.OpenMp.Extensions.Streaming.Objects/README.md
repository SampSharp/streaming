# SampSharp.OpenMp.Extensions.Streaming.Objects

Streamed objects: create as many as you like; each player only gets the nearest ones.

```cs
context.UseEntities().UseDynamicObjects(o => o.MaxStreamedPerPlayer = 700);

var gate = objects.CreateObject(980, new Vector3(0, 0, 4), Vector3.Zero, streamDistance: 250);
gate.Move(new Vector3(0, 0, -2), 3);
```

Events: `OnDynamicObjectStreamIn(DynamicObject, Player)`, `OnDynamicObjectStreamOut(DynamicObject, Player)`,
`OnDynamicObjectMoved(DynamicObject)`. Material, material text and camera collision are applied every time an object is
streamed in.
