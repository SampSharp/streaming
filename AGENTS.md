# SampSharp streaming: guide for AI agents

## Rules

- Never commit or push directly to `main`; work on a feature branch.
- Never create or push tags unprompted.
- Reference SampSharp with `PackageReference` (version in `Directory.Packages.props`), never with `ProjectReference`.

## Structure

- `src/SampSharp.OpenMp.Extensions.Streaming`: spatial index, `StreamedComponent`, `StreamLayer`,
  `PlayerStreamLayer`, `GlobalStreamLayer`, `StreamingSystem`.
- `src/SampSharp.OpenMp.Extensions.Streaming.<Objects|Actors|Areas>`: one package per streamed type.
- `test/<project>.Tests`: xUnit v3 and Shouldly, with the fakes in `test/Shared`.
- `test/TestMode.Streaming`: scenarios to walk through with a client.

## Adding a streamed type

- The item is a `StreamedComponent` which a service adds to a new entity, with an optional parent.
- Its layer derives from `PlayerStreamLayer` or `GlobalStreamLayer`, creates items with `AddItem` and is added with
  `AddStreamLayer<T>()`, or `AddStreamLayer<T, TService>()` when it is also the service.
- Check the room in the pool of the server before creating anything (`GetFreeSlots` or `FreeSlots`): open.mp returns
  nothing when a pool is full, and SampSharp crashes on that.
- Override `FollowsNatively` when the client moves the streamed instances of an attached item itself.
- The base raises the stream events. A `GlobalStreamLayer` calls `RaiseStreamIn` and `RaiseStreamOut` itself, when a
  player starts and stops seeing the item.
- Keep native calls behind `IWorldService` or another interface, so the layer can be tested without a server.

## SampSharp events

- Pass **entity identifiers** (`item.Entity`) to `IEventDispatcher.Invoke`, not components: a handler which asks for a
  component fails with an `InvalidCastException` otherwise.
- A handler which asks for a component of another type is skipped. `OnDynamicStreamIn` relies on this.
- SampSharp converts numbers and enums to the type the handler declares.
- Test events through the real dispatcher (`RealEvents`); a fake dispatcher does not catch mistakes in arguments.

## Code conventions

- `.editorconfig` is authoritative. Namespace `SampSharp.Entities.Extensions.Streaming`.
- Name tests `<subject>_should_<scenario>`.

## Building and testing

```
dotnet test SampSharp.Streaming.slnx
```
