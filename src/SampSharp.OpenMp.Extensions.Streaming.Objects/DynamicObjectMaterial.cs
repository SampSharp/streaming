namespace SampSharp.Entities.SAMP.Streaming;

internal abstract record DynamicObjectMaterial
{
    public abstract void Apply(PlayerObject target, int index);

    public sealed record Texture(int ModelId, string TxdName, string TextureName, Color Color) : DynamicObjectMaterial
    {
        public override void Apply(PlayerObject target, int index)
        {
            target.SetMaterial(index, ModelId, TxdName, TextureName, Color);
        }
    }

    public sealed record Text(string Value, ObjectMaterialSize Size, string FontFace, int FontSize, bool Bold, Color ForeColor,
        Color BackColor, ObjectMaterialTextAlign Alignment) : DynamicObjectMaterial
    {
        public override void Apply(PlayerObject target, int index)
        {
            target.SetMaterialText(index, Value, Size, FontFace, FontSize, Bold, ForeColor, BackColor, Alignment);
        }
    }
}
