using System.Numerics;
using SampSharp.Entities.SAMP;

namespace SampSharp.Entities.Extensions.Streaming;

/// <summary>
/// An icon on the map of the players near it.
/// </summary>
public class DynamicMapIcon : StreamedComponent
{
    private MapIcon _icon;
    private Color _color;
    private MapIconType _style;

    /// <summary>
    /// Initializes a new instance of the <see cref="DynamicMapIcon" /> class, for mocks and fakes in tests. It is not streamed.
    /// </summary>
    protected DynamicMapIcon() : this(default, default, default, default, 0)
    {
    }

    internal DynamicMapIcon(Vector3 position, MapIcon icon, Color color, MapIconType style, float streamDistance)
        : base(position, streamDistance)
    {
        _icon = icon;
        _color = color;
        _style = style;
    }

    /// <summary>Gets or sets the icon.</summary>
    public virtual MapIcon Icon
    {
        get => _icon;
        set
        {
            _icon = value;
            NotifyChanged(StreamedProperty.Appearance);
        }
    }

    /// <summary>Gets or sets the color.</summary>
    public virtual Color Color
    {
        get => _color;
        set
        {
            _color = value;
            NotifyChanged(StreamedProperty.Appearance);
        }
    }

    /// <summary>Gets or sets where the icon is shown.</summary>
    public virtual MapIconType Style
    {
        get => _style;
        set
        {
            _style = value;
            NotifyChanged(StreamedProperty.Appearance);
        }
    }
}
