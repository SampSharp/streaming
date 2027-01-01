using System.Numerics;
using SampSharp.Entities.SAMP;

namespace SampSharp.Entities.Extensions.Streaming;

/// <summary>
/// A pickup which exists while a player is near it.
/// </summary>
public class DynamicPickup : StreamedComponent
{
    private int _model;
    private PickupType _type;

    /// <summary>
    /// Initializes a new instance of the <see cref="DynamicPickup" /> class, for mocks and fakes in tests. It is not streamed.
    /// </summary>
    protected DynamicPickup() : this(0, default, default, 0)
    {
    }

    internal DynamicPickup(int model, PickupType type, Vector3 position, float streamDistance) : base(position, streamDistance)
    {
        _model = model;
        _type = type;
    }

    /// <summary>Gets or sets the model.</summary>
    public virtual int Model
    {
        get => _model;
        set
        {
            _model = value;
            NotifyChanged(StreamedProperty.Model);
        }
    }

    /// <summary>Gets or sets the type, which decides how the pickup behaves.</summary>
    public virtual PickupType SpawnType
    {
        get => _type;
        set
        {
            _type = value;
            NotifyChanged(StreamedProperty.Appearance);
        }
    }
}
