using System.Numerics;

namespace SampSharp.Entities.SAMP.Streaming;

/// <summary>
/// A race checkpoint which a player gets when near it. A player has one race checkpoint at a time: the one with the
/// highest priority, then the nearest.
/// </summary>
public class DynamicRaceCheckpoint : StreamedComponent
{
    private CheckpointType _type;
    private Vector3 _nextPosition;
    private float _size;

    internal DynamicRaceCheckpoint(CheckpointType type, Vector3 position, Vector3 nextPosition, float size, float streamDistance)
        : base(position, streamDistance)
    {
        _type = type;
        _nextPosition = nextPosition;
        _size = size;
    }

    /// <summary>Gets or sets the type.</summary>
    public CheckpointType CheckpointType
    {
        get => _type;
        set
        {
            _type = value;
            NotifyChanged(StreamedProperty.Appearance);
        }
    }

    /// <summary>Gets or sets the position to which the arrow points.</summary>
    public Vector3 NextPosition
    {
        get => _nextPosition;
        set
        {
            _nextPosition = value;
            NotifyChanged(StreamedProperty.Appearance);
        }
    }

    /// <summary>Gets or sets the size.</summary>
    public float Size
    {
        get => _size;
        set
        {
            _size = value;
            NotifyChanged(StreamedProperty.Appearance);
        }
    }
}
