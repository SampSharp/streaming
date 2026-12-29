# SampSharp.OpenMp.Extensions.Streaming.Objects

Streamed objects: create as many as you like; each player only gets the nearest ones.

```cs
context.UseEntities().UseDynamicObjects(o => o.MaxStreamedPerPlayer = 700);

var gate = objects.CreateObject(980, new Vector3(0, 0, 4), Vector3.Zero, streamDistance: 250);
gate.Move(new Vector3(0, 0, -2), 3);
```

`Edit`, `AttachCamera` and `GetDynamicObject` of `IDynamicObjectService` work like their counterparts for a
`PlayerObject`; an edited or watched object stays streamed in, and the result of editing is not applied by itself.

Events: `OnPlayerEditDynamicObject(Player, DynamicObject, ObjectEditResponse, Vector3 position, Vector3 rotation)`,
`OnPlayerSelectDynamicObject(Player, DynamicObject, Vector3)`,
`OnPlayerShootDynamicObject(Player, DynamicObject, PlayerBulletData)` (return `false` to reject the hit),
`OnDynamicObjectMoved(DynamicObject)`, and `OnDynamicStreamIn` and `OnDynamicStreamOut` with a `DynamicObject`
and a `Player`. Material, material text and camera collision are applied every time an object is
streamed in.
