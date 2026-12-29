using System.Numerics;

namespace SampSharp.Entities.SAMP.Streaming;

/// <summary>
/// A pickup which exists while a player is near it.
/// </summary>
public class DynamicPickup : StreamedComponent
{
    private int _model;
    private PickupType _type;

    internal DynamicPickup(int model, PickupType type, Vector3 position, float streamDistance) : base(position, streamDistance)
    {
        _model = model;
        _type = type;
    }

    /// <summary>Gets or sets the model.</summary>
    public int Model
    {
        get => _model;
        set
        {
            _model = value;
            NotifyChanged(StreamedProperty.Model);
        }
    }

    /// <summary>Gets or sets the type, which decides how the pickup behaves.</summary>
    public PickupType SpawnType
    {
        get => _type;
        set
        {
            _type = value;
            NotifyChanged(StreamedProperty.Appearance);
        }
    }
}
