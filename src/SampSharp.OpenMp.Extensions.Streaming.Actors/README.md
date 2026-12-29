# SampSharp.OpenMp.Extensions.Streaming.Actors

Streamed actors: an actor exists while at least one player is near it, so you can define more actors than open.mp
allows at once.

```cs
context.UseEntities().UseDynamicActors();

var guard = actors.CreateActor(71, new Vector3(0, 0, 3), angle: 90);
```

An actor cannot be shown to or hidden from a single player: open.mp has actors only for all players at once.

Events: `OnPlayerGiveDamageDynamicActor(Player, DynamicActor, float amount, uint weapon, BodyPart part)`, and
`OnDynamicStreamIn` and `OnDynamicStreamOut` with a `DynamicActor` and a `Player`.
