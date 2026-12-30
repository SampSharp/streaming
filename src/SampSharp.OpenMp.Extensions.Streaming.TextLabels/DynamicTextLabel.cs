using System.Numerics;

namespace SampSharp.Entities.SAMP.Streaming;

/// <summary>
/// A 3D text label which exists for the players near it.
/// </summary>
public class DynamicTextLabel : StreamedComponent
{
    private string _text;
    private Color _color;
    private float _drawDistance;
    private bool _testLos;

    internal DynamicTextLabel(string text, Color color, Vector3 position, float drawDistance, float streamDistance, bool testLos)
        : base(position, streamDistance)
    {
        ArgumentNullException.ThrowIfNull(text);
        _text = text;
        _color = color;
        _drawDistance = drawDistance;
        _testLos = testLos;
    }

    /// <inheritdoc />
    protected override bool FollowsNatively => AttachedTo is Player or Vehicle;

    /// <summary>Gets or sets the text.</summary>
    public string Text
    {
        get => _text;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            _text = value;
            NotifyChanged(StreamedProperty.Appearance);
        }
    }

    /// <summary>Gets or sets the color of the text.</summary>
    public Color Color
    {
        get => _color;
        set
        {
            _color = value;
            NotifyChanged(StreamedProperty.Appearance);
        }
    }

    /// <summary>Gets or sets the distance from which the client draws the label.</summary>
    public float DrawDistance
    {
        get => _drawDistance;
        set
        {
            _drawDistance = value;
            NotifyChanged(StreamedProperty.Model);
        }
    }

    /// <summary>Gets or sets whether the label is hidden behind objects.</summary>
    public bool TestLos
    {
        get => _testLos;
        set
        {
            _testLos = value;
            NotifyChanged(StreamedProperty.Model);
        }
    }
}
