namespace SampSharp.Entities.Extensions.Streaming;

/// <summary>
/// Identifies a property of a streamed item which affects the instances which are streamed in.
/// </summary>
public enum StreamedProperty
{
    /// <summary>The position.</summary>
    Position,

    /// <summary>The virtual world.</summary>
    VirtualWorld,

    /// <summary>The rotation.</summary>
    Rotation,

    /// <summary>Another property of the appearance.</summary>
    Appearance,

    /// <summary>The movement.</summary>
    Movement,

    /// <summary>The model.</summary>
    Model,

    /// <summary>What the item is attached to.</summary>
    Attachment
}
