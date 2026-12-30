# SampSharp.OpenMp.Extensions.Streaming.Pickups

Streamed pickups for SampSharp. Enable them with `UseDynamicPickups()` and create them with `IDynamicPickupService`.

A pickup exists once for all players. Players which may not see it have it hidden, and open.mp only shows it within its
own stream radius.

Events: `OnPlayerPickUpDynamicPickup(Player, DynamicPickup)`, `OnDynamicStreamIn` and `OnDynamicStreamOut`.
