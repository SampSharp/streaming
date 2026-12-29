# SampSharp.OpenMp.Extensions.Streaming.Actors

Streamed actors: an actor exists while at least one player is near it, so you can define more actors than open.mp
allows at once.

```cs
context.UseEntities().UseDynamicActors();

var guard = actors.CreateActor(71, new Vector3(0, 0, 3), angle: 90);
```

Events: `OnDynamicActorStreamIn(DynamicActor)`,
`OnPlayerGiveDamageDynamicActor(Player, DynamicActor, float amount, uint weapon, BodyPart part)`.
