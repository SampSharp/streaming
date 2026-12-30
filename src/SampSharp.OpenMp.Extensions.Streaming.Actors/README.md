# SampSharp.OpenMp.Extensions.Streaming.Actors

Streamed actors: an actor exists while at least one player is near it, so you can define more actors than open.mp
allows at once.

```cs
context.UseEntities().UseDynamicActors();

var guard = actors.CreateActor(71, new Vector3(0, 0, 3), angle: 90);
```

`ShowFor`, `HideFor`, `Interior` and `Filter` work per player, although open.mp has actors only for all players at once:
the streamer stops the message which shows the actor to a player who may not see it. open.mp still counts the actor as
streamed in for that player, including for its limit of actors per player.

A new actor is created on the next server tick, but open.mp shows actors to players at its own pace, set by
`network.stream_rate` (1 second by default).

Events: `OnPlayerGiveDamageDynamicActor(Player, DynamicActor, float amount, uint weapon, BodyPart part)`, and
`OnDynamicStreamIn` and `OnDynamicStreamOut` with a `DynamicActor` and a `Player`.
