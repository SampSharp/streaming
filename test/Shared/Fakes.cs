using System.Numerics;
using System.Runtime.CompilerServices;
using SampSharp.Entities;
using SampSharp.Entities.SAMP;

namespace SampSharp.Entities.Extensions.Streaming.Tests;

internal sealed class FakeTimeProvider : TimeProvider
{
    private long _timestamp;

    public override long TimestampFrequency => TimeSpan.TicksPerSecond;

    public override long GetTimestamp()
    {
        return _timestamp;
    }

    public void Advance(TimeSpan time)
    {
        _timestamp += time.Ticks;
    }
}

internal sealed class FakeEventDispatcher : IEventDispatcher
{
    public List<(string Name, object[] Arguments)> Events { get; } = [];

    public Action<string, object[]>? Handler { get; set; }

    public IEnumerable<string> Names => Events.Select(x => x.Name);

    public void Invoke(string name, params ReadOnlySpan<object> arguments)
    {
        var args = arguments.ToArray();
        Events.Add((name, args));
        Handler?.Invoke(name, args);
    }

    public T InvokeAs<T>(string name, T defaultValue, params ReadOnlySpan<object> arguments)
    {
        Invoke(name, arguments);
        return defaultValue;
    }

    public void InvokeUnboxed<TArgs>(string name, TArgs arguments) where TArgs : struct, ITuple
    {
        Invoke(name, ToArray(arguments));
    }

    public TResult InvokeAsUnboxed<TArgs, TResult>(string name, TResult defaultValue, TArgs arguments)
        where TArgs : struct, ITuple
    {
        return InvokeAs(name, defaultValue, ToArray(arguments));
    }

    private static object[] ToArray<TArgs>(TArgs arguments) where TArgs : struct, ITuple
    {
        return Enumerable.Range(0, arguments.Length).Select(i => arguments[i]!).ToArray();
    }

    public void UseMiddleware(string name, Func<EventDelegate, EventDelegate> middleware)
    {
        throw new NotSupportedException();
    }
}

internal class TestPlayer : Player
{
    private Vector3 _position;

    public TestPlayer() : base(null!, default)
    {
    }

    public override Vector3 Position
    {
        get => _position;
        set => _position = value;
    }

    public override int VirtualWorld { get; set; }
    public override int Interior { get; set; }
    public override Vector3 CameraPosition { get; set; }
    public override Vector3 Velocity { get; set; }
    public override Vehicle? Vehicle => CurrentVehicle;
    public Vehicle? CurrentVehicle { get; set; }
    public PlayerState CurrentState { get; set; } = PlayerState.OnFoot;
    public override PlayerState State => CurrentState;
    public bool Npc { get; set; }
    public override bool IsNpc => Npc;

    // There is no native player to release.
    protected override void OnDestroyComponent()
    {
    }
}

internal static class TestWorld
{
    // The entity manager of SampSharp is internal; components only work when they are added to it.
    public static IEntityManager CreateEntityManager()
    {
        var type = typeof(IEntityManager).Assembly.GetType("SampSharp.Entities.EntityManager", true)!;
        return (IEntityManager)Activator.CreateInstance(type)!;
    }

    public static TestPlayer AddPlayer(this IEntityManager entityManager, Vector3 position = default)
    {
        var player = new TestPlayer { Position = position };
        entityManager.AddComponent(EntityId.NewEntityId(), player);
        return player;
    }
}
