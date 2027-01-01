using SampSharp.Entities.SAMP;

namespace SampSharp.Entities.Extensions.Streaming;

/// <summary>
/// A material of a <see cref="DynamicObject" />: a <see cref="Texture" /> or a <see cref="Text" />.
/// </summary>
public abstract record DynamicObjectMaterial
{
    private DynamicObjectMaterial()
    {
    }

    internal abstract void Apply(PlayerObject target, int index);

    /// <summary>A texture of another model.</summary>
    /// <param name="ModelId">The model which has the texture.</param>
    /// <param name="TxdName">The name of the texture dictionary.</param>
    /// <param name="TextureName">The name of the texture.</param>
    /// <param name="Color">The color of the material.</param>
    public sealed record Texture(int ModelId, string TxdName, string TextureName, Color Color) : DynamicObjectMaterial
    {
        internal override void Apply(PlayerObject target, int index)
        {
            target.SetMaterial(index, ModelId, TxdName, TextureName, Color);
        }
    }

    /// <summary>A text.</summary>
    /// <param name="Value">The text.</param>
    /// <param name="Size">The size of the material.</param>
    /// <param name="FontFace">The font.</param>
    /// <param name="FontSize">The size of the font.</param>
    /// <param name="Bold">Whether the text is bold.</param>
    /// <param name="ForeColor">The color of the text.</param>
    /// <param name="BackColor">The color of the background.</param>
    /// <param name="Alignment">The alignment of the text.</param>
    public sealed record Text(string Value, ObjectMaterialSize Size, string FontFace, int FontSize, bool Bold, Color ForeColor,
        Color BackColor, ObjectMaterialTextAlign Alignment) : DynamicObjectMaterial
    {
        internal override void Apply(PlayerObject target, int index)
        {
            target.SetMaterialText(index, Value, Size, FontFace, FontSize, Bold, ForeColor, BackColor, Alignment);
        }
    }
}
