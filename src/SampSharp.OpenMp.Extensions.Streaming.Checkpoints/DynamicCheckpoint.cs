using System.Numerics;

namespace SampSharp.Entities.Extensions.Streaming;

/// <summary>
/// A checkpoint which a player gets when near it. A player has one checkpoint at a time: the one with the highest
/// priority, then the nearest.
/// </summary>
public class DynamicCheckpoint : StreamedComponent
{
    private float _size;

    /// <summary>
    /// Initializes a new instance of the <see cref="DynamicCheckpoint" /> class, for mocks and fakes in tests. It is not streamed.
    /// </summary>
    protected DynamicCheckpoint() : this(default, 0, 0)
    {
    }

    internal DynamicCheckpoint(Vector3 position, float size, float streamDistance) : base(position, streamDistance)
    {
        _size = size;
    }

    /// <summary>Gets or sets the size.</summary>
    public virtual float Size
    {
        get => _size;
        set
        {
            _size = value;
            NotifyChanged(StreamedProperty.Appearance);
        }
    }
}
