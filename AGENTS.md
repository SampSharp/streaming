# SampSharp streaming: guide for AI agents

## Rules

- Never commit or push directly to `main`; work on a feature branch.
- Never create or push tags unprompted.
- Reference SampSharp with `PackageReference` (version in `Directory.Packages.props`), never with `ProjectReference`.

## Structure

- `src/SampSharp.OpenMp.Extensions.Streaming`: spatial index, `StreamedComponent`, `PlayerStreamLayer`,
  `GlobalStreamLayer`, `StreamingSystem`.
- `src/SampSharp.OpenMp.Extensions.Streaming.<Objects|Actors|Areas>`: one package per streamed type.
- `test/<project>.Tests`: xUnit v3 and Shouldly, with the fakes in `test/Shared`.
- `test/TestMode.Streaming`: scenarios to walk through with a client.

## Adding a streamed type

- The item is a `StreamedComponent` which a service adds to a new entity, with an optional parent.
- Its layer derives from `PlayerStreamLayer` or `GlobalStreamLayer` and is added with `AddStreamLayer<T>()`.
- Keep native calls behind `IWorldService` or another interface, so the layer can be tested without a server.

## SampSharp events

- Pass **entity identifiers** (`item.Entity`) to `IEventDispatcher.Invoke`, not components: a handler which asks for a
  component fails with an `InvalidCastException` otherwise.
- A handler of a SampSharp event must declare the value types exactly as SampSharp passes them
  (`OnPlayerInteriorChange` passes `uint`).
- Test events through the real dispatcher (`RealEvents`); a fake dispatcher does not catch either mistake.

## Code conventions

- `.editorconfig` is authoritative. Namespace `SampSharp.Entities.SAMP.Streaming`.
- Name tests `<subject>_should_<scenario>`.

## Building and testing

```
dotnet test SampSharp.Streaming.slnx
```
