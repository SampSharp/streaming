using System.Numerics;

namespace SampSharp.Entities.SAMP.Streaming;

/// <summary>
/// A checkpoint which a player gets when near it. A player has one checkpoint at a time: the one with the highest
/// priority, then the nearest.
/// </summary>
public class DynamicCheckpoint : StreamedComponent
{
    private float _size;

    internal DynamicCheckpoint(Vector3 position, float size, float streamDistance) : base(position, streamDistance)
    {
        _size = size;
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
