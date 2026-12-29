using System.Numerics;

namespace SampSharp.Entities.SAMP.Streaming;

/// <summary>
/// An icon on the map of the players near it.
/// </summary>
public class DynamicMapIcon : StreamedComponent
{
    private MapIcon _icon;
    private Color _color;
    private MapIconType _style;

    internal DynamicMapIcon(Vector3 position, MapIcon icon, Color color, MapIconType style, float streamDistance)
        : base(position, streamDistance)
    {
        _icon = icon;
        _color = color;
        _style = style;
    }

    /// <summary>Gets or sets the icon.</summary>
    public MapIcon Icon
    {
        get => _icon;
        set
        {
            _icon = value;
            NotifyChanged(StreamedProperty.Appearance);
        }
    }

    /// <summary>Gets or sets the color.</summary>
    public Color Color
    {
        get => _color;
        set
        {
            _color = value;
            NotifyChanged(StreamedProperty.Appearance);
        }
    }

    /// <summary>Gets or sets where the icon is shown.</summary>
    public MapIconType Style
    {
        get => _style;
        set
        {
            _style = value;
            NotifyChanged(StreamedProperty.Appearance);
        }
    }
}
