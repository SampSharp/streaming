using Microsoft.Extensions.DependencyInjection;

namespace SampSharp.Entities.Extensions.Streaming.Tests;

// The event dispatcher of SampSharp, so tests see what a game mode receives. It is internal, so it is created by
// reflection.
internal static class RealEvents
{
    public static IEventDispatcher Create(IEntityManager entityManager, object system)
    {
        var assembly = typeof(IEventDispatcher).Assembly;
        var registry = new Registry(system.GetType());

        var services = new ServiceCollection()
            .AddLogging()
            .AddSingleton(entityManager)
            .AddSingleton<ISystemRegistry>(registry)
            .AddSingleton(system.GetType(), system)
            .AddSingleton(typeof(IUnhandledExceptionHandler),
                assembly.GetType("SampSharp.Entities.UnhandledExceptionHandlerImpl", true)!)
            .BuildServiceProvider();

        var dispatcher = (IEventDispatcher)ActivatorUtilities.CreateInstance(services,
            assembly.GetType("SampSharp.Entities.EventDispatcher", true)!);
        registry.Load();
        return dispatcher;
    }

    private sealed class Registry(Type type) : ISystemRegistry
    {
        private Action? _handlers;

        public void Load() => _handlers?.Invoke();

        public ReadOnlyMemory<ISystem> Get(Type systemType) => default;

        public ReadOnlyMemory<ISystem> Get<TSystem>() where TSystem : ISystem => default;

        public ReadOnlyMemory<Type> GetSystemTypes() => new[] { type };

        public void Register(Action handler) => _handlers += handler;
    }
}
