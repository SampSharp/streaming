using System.Numerics;

namespace SampSharp.Entities.SAMP.Streaming;

/// <summary>
/// An actor which exists while a player is near it. open.mp has actors only for all players at once: it shows an actor
/// to every player in its virtual world within the stream radius of the server, so an actor cannot be shown to or hidden
/// from a single player. <see cref="StreamedComponent.Interior" /> and <see cref="StreamedComponent.Filter" /> only decide
/// which players keep it in existence.
/// </summary>
public class DynamicActor : StreamedComponent
{
    private int _skin;
    private float _angle;
    private float _health = 100;
    private bool _invulnerable = true;

    internal DynamicActor(int skin, Vector3 position, float angle, float streamDistance) : base(position, streamDistance)
    {
        _skin = skin;
        _angle = angle;
    }

    /// <summary>
    /// Gets or sets the skin.
    /// </summary>
    public int Skin
    {
        get => _skin;
        set
        {
            _skin = value;
            NotifyChanged(StreamedProperty.Appearance);
        }
    }

    /// <summary>
    /// Gets or sets the facing angle in degrees.
    /// </summary>
    public float Angle
    {
        get => _angle;
        set
        {
            _angle = value;
            NotifyChanged(StreamedProperty.Rotation);
        }
    }

    /// <summary>
    /// Gets or sets the health. The game mode decides what damage does, see <c>OnPlayerGiveDamageDynamicActor</c>.
    /// </summary>
    public float Health
    {
        get => _health;
        set
        {
            _health = value;
            NotifyChanged(StreamedProperty.Appearance);
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether the actor is invulnerable.
    /// </summary>
    public bool IsInvulnerable
    {
        get => _invulnerable;
        set
        {
            _invulnerable = value;
            NotifyChanged(StreamedProperty.Appearance);
        }
    }

    internal DynamicActorAnimation? Animation { get; private set; }

    /// <summary>
    /// Applies an animation, also every time the actor is created again.
    /// </summary>
    public void ApplyAnimation(string library, string name, float delta, bool loop, bool lockX, bool lockY, bool freeze, TimeSpan time)
    {
        ArgumentNullException.ThrowIfNull(library);
        ArgumentNullException.ThrowIfNull(name);
        Animation = new DynamicActorAnimation(library, name, delta, loop, lockX, lockY, freeze, time);
        NotifyChanged(StreamedProperty.Movement);
    }

    /// <summary>
    /// Clears the animation.
    /// </summary>
    public void ClearAnimations()
    {
        Animation = null;
        NotifyChanged(StreamedProperty.Movement);
    }

    /// <summary>Not supported: actors are visible to every player.</summary>
    public override void ShowFor(Player player) => throw PerPlayerNotSupported();

    /// <summary>Not supported: actors are visible to every player.</summary>
    public override void HideFor(Player player) => throw PerPlayerNotSupported();

    /// <summary>Not supported: set <see cref="StreamedComponent.IsEnabled" /> to hide an actor from every player.</summary>
    public override void HideForAll() => throw PerPlayerNotSupported();

    /// <inheritdoc />
    protected override void ValidateVirtualWorld(int virtualWorld)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(virtualWorld);
    }

    private static NotSupportedException PerPlayerNotSupported()
    {
        return new NotSupportedException("open.mp cannot show or hide an actor for a single player. Use virtual worlds.");
    }
}

internal sealed record DynamicActorAnimation(string Library, string Name, float Delta, bool Loop, bool LockX, bool LockY,
    bool Freeze, TimeSpan Time);
