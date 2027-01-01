using System.Numerics;

namespace SampSharp.Entities.Extensions.Streaming;

/// <summary>
/// A part of the world to which items can be limited, see <see cref="StreamedComponent.Area" />. The areas of the Areas
/// package implement this.
/// </summary>
public interface IStreamArea
{
    /// <summary>
    /// Determines whether a point is inside the area.
    /// </summary>
    /// <param name="point">The point.</param>
    bool Contains(Vector3 point);
}
