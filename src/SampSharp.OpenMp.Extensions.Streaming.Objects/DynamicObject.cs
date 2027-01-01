using System.Numerics;
using SampSharp.Entities.SAMP;

namespace SampSharp.Entities.Extensions.Streaming;

/// <summary>
/// An object which is created for the players which are near it.
/// </summary>
public class DynamicObject : StreamedComponent
{
    private readonly TimeProvider _timeProvider;
    private readonly Dictionary<int, DynamicObjectMaterial> _materials = [];
    private Vector3 _rotation;
    private bool _cameraCollision = true;
    private Movement? _movement;
    private Vector3 _attachmentRotation;
    private bool _syncRotation = true;

    /// <summary>
    /// Initializes a new instance of the <see cref="DynamicObject" /> class, for mocks and fakes in tests. It is not streamed.
    /// </summary>
    protected DynamicObject() : this(TimeProvider.System, 0, default, default, 0, 0)
    {
    }

    internal DynamicObject(TimeProvider timeProvider, int modelId, Vector3 position, Vector3 rotation, float streamDistance,
        float drawDistance) : base(position, streamDistance)
    {
        _timeProvider = timeProvider;
        _rotation = rotation;
        _modelId = modelId;
        DrawDistance = drawDistance;
    }

    /// <summary>
    /// Gets the model ID.
    /// </summary>
    private int _modelId;

    /// <summary>
    /// Gets or sets the model of the object. Changing it creates the object again for the players which see it.
    /// </summary>
    public virtual int ModelId
    {
        get => _modelId;
        set
        {
            _modelId = value;
            NotifyChanged(StreamedProperty.Model);
        }
    }

    /// <summary>
    /// Gets the draw distance, or 0 for the default of the model.
    /// </summary>
    public virtual float DrawDistance { get; }

    /// <summary>
    /// Gets or sets the position. Setting it stops a movement.
    /// </summary>
    public override Vector3 Position
    {
        get => _movement is { } m ? Vector3.Lerp(m.From, m.To, Progress(m)) : base.Position;
        set
        {
            _movement = null;
            base.Position = value;
        }
    }

    /// <summary>
    /// Gets or sets the rotation in degrees. Setting it during a movement cancels the rotation of the movement.
    /// </summary>
    public virtual Vector3 Rotation
    {
        get => _movement is { TargetRotation: { } target } m ? Vector3.Lerp(_rotation, target, Progress(m)) : _rotation;
        set
        {
            if (_movement is { } m)
            {
                _movement = m with { TargetRotation = null };
            }

            _rotation = value;
            NotifyChanged(StreamedProperty.Rotation);
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether cameras collide with the object.
    /// </summary>
    public virtual bool HasCameraCollision
    {
        get => _cameraCollision;
        set
        {
            if (_cameraCollision == value)
            {
                return;
            }

            _cameraCollision = value;

            // Collision cannot be enabled again on an existing object.
            NotifyChanged(value ? StreamedProperty.Rotation : StreamedProperty.Appearance);
        }
    }

    /// <summary>
    /// Gets a value indicating whether the object is moving.
    /// </summary>
    public virtual bool IsMoving => _movement is not null;

    /// <summary>
    /// Gets the rotation of the object relative to what it is attached to.
    /// </summary>
    public virtual Vector3 AttachmentRotation => _attachmentRotation;

    /// <summary>
    /// Gets whether an object which is attached to another object rotates along with it.
    /// </summary>
    public virtual bool SyncRotation => _syncRotation;

    /// <inheritdoc />
    protected override bool FollowsNatively => AttachedTo is Player or Vehicle or DynamicObject;

    /// <summary>
    /// Attaches the object to a player with a rotation.
    /// </summary>
    public virtual void AttachTo(Player target, Vector3 offset, Vector3 rotation)
    {
        PrepareAttachment(rotation, true);
        AttachTo(target, offset);
    }

    /// <summary>
    /// Attaches the object to a vehicle with a rotation.
    /// </summary>
    public virtual void AttachTo(Vehicle target, Vector3 offset, Vector3 rotation)
    {
        PrepareAttachment(rotation, true);
        AttachTo(target, offset);
    }

    /// <summary>
    /// Attaches the object to another dynamic object with a rotation.
    /// </summary>
    public virtual void AttachTo(DynamicObject target, Vector3 offset, Vector3 rotation, bool syncRotation = true)
    {
        PrepareAttachment(rotation, syncRotation);
        AttachTo((StreamedComponent)target, offset);
    }

    /// <summary>
    /// Gets the position to which the object is moving, or <see langword="null" />.
    /// </summary>
    public virtual Vector3? TargetPosition => _movement?.To;

    internal Vector3 MoveTarget => _movement?.To ?? base.Position;

    internal Vector3 MoveTargetRotation => _movement?.TargetRotation ?? new Vector3(-1000);

    internal float MoveSpeed => _movement?.Speed ?? 0;

    internal bool HasArrived => _movement is { } m && Progress(m) >= 1;

    internal IReadOnlyDictionary<int, DynamicObjectMaterial> Materials => _materials;

    /// <summary>
    /// Moves the object, also for players who stream it in later.
    /// </summary>
    /// <param name="position">The position to move to.</param>
    /// <param name="speed">The speed in units per second.</param>
    /// <param name="rotation">The rotation to end with, or <see langword="null" /> to keep the rotation.</param>
    /// <returns>The time the movement takes.</returns>
    public virtual TimeSpan Move(Vector3 position, float speed, Vector3? rotation = null)
    {
        if (!float.IsFinite(speed) || speed <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(speed), speed, "The speed must be positive.");
        }

        var from = Position;
        var fromRotation = Rotation;
        var duration = TimeSpan.FromSeconds(Vector3.Distance(from, position) / speed);

        // Keep the current position as the base of the new movement, which validates the position.
        _movement = null;
        base.Position = from;
        _rotation = fromRotation;
        _movement = new Movement(from, position, rotation, speed, _timeProvider.GetTimestamp(), duration);

        NotifyChanged(StreamedProperty.Movement);
        return duration;
    }

    /// <summary>
    /// Stops the movement at the current position.
    /// </summary>
    public virtual void Stop()
    {
        if (_movement is null)
        {
            return;
        }

        var position = Position;
        _rotation = Rotation;
        _movement = null;
        base.Position = position;
        NotifyChanged(StreamedProperty.Rotation);
    }

    /// <summary>
    /// Replaces a texture of the object.
    /// </summary>
    public virtual void SetMaterial(int materialIndex, int modelId, string txdName, string textureName, Color color = default)
    {
        ArgumentNullException.ThrowIfNull(txdName);
        ArgumentNullException.ThrowIfNull(textureName);
        SetMaterial(materialIndex, new DynamicObjectMaterial.Texture(modelId, txdName, textureName, color));
    }

    /// <summary>
    /// Writes a text on the object.
    /// </summary>
    public virtual void SetMaterialText(int materialIndex, string text, ObjectMaterialSize materialSize, string fontFace, int fontSize,
        bool bold, Color foreColor, Color backColor, ObjectMaterialTextAlign textAlignment)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(fontFace);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(text.Length, 2048, nameof(text));
        ArgumentOutOfRangeException.ThrowIfGreaterThan(fontSize, 255);
        SetMaterial(materialIndex, new DynamicObjectMaterial.Text(text, materialSize, fontFace, fontSize, bold, foreColor, backColor,
            textAlignment));
    }

    /// <summary>
    /// Updates the index of a moving object. Returns whether it arrived.
    /// </summary>
    /// <summary>
    /// Gets a material of the object, or <see langword="null" />.
    /// </summary>
    public virtual DynamicObjectMaterial? GetMaterial(int materialIndex)
    {
        return _materials.GetValueOrDefault(materialIndex);
    }

    internal bool AdvanceMovement()
    {
        if (_movement is not { } m)
        {
            return false;
        }

        if (!HasArrived)
        {
            InvalidateBounds();
            return false;
        }

        _rotation = m.TargetRotation ?? _rotation;
        _movement = null;
        base.Position = m.To;
        return true;
    }

    private void PrepareAttachment(Vector3 rotation, bool syncRotation)
    {
        Stop();
        _attachmentRotation = rotation;
        _syncRotation = syncRotation;
    }

    private void SetMaterial(int materialIndex, DynamicObjectMaterial material)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(materialIndex);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(materialIndex, 15);
        _materials[materialIndex] = material;
        NotifyChanged(StreamedProperty.Appearance);
    }

    private float Progress(Movement movement)
    {
        if (movement.Duration <= TimeSpan.Zero)
        {
            return 1;
        }

        return (float)Math.Clamp(_timeProvider.GetElapsedTime(movement.Start) / movement.Duration, 0, 1);
    }

    private sealed record Movement(Vector3 From, Vector3 To, Vector3? TargetRotation, float Speed, long Start, TimeSpan Duration);
}
