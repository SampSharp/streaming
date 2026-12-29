# SampSharp.OpenMp.Extensions.Streaming.MapIcons

Streamed map icons for SampSharp. Enable them with `UseDynamicMapIcons()` and create them with
`IDynamicMapIconService`.

A player has 100 icon slots. Set `FirstIconId` and `IconCount` to leave slots for the icons the game mode sets itself.

Events: `OnDynamicStreamIn` and `OnDynamicStreamOut`.
