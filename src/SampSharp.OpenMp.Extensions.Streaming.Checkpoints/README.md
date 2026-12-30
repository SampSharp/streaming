# SampSharp.OpenMp.Extensions.Streaming.Checkpoints

Streamed checkpoints and race checkpoints for SampSharp. Enable them with `UseDynamicCheckpoints()` and create them with
`IDynamicCheckpointService`.

A player has one checkpoint and one race checkpoint at a time: the one with the highest priority, then the nearest.
Do not set checkpoints of players yourself while using these.

Events: `OnPlayerEnterDynamicCheckpoint`, `OnPlayerLeaveDynamicCheckpoint`, `OnPlayerEnterDynamicRaceCheckpoint`,
`OnPlayerLeaveDynamicRaceCheckpoint`, `OnDynamicStreamIn` and `OnDynamicStreamOut`.
