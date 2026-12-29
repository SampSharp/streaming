using System.Numerics;

namespace TestMode.Streaming.Scenarios;

/// <summary>The places of the scenarios, on the flat farmland in the middle of the map.</summary>
internal static class Locations
{
    public static readonly Vector3 Lobby = new(0, 0, 3.1f);
    public static readonly Vector3 Forest = new(-200, 150, 3.1f);
    public static readonly Vector3 Gate = new(40, 0, 3.1f);
    public static readonly Vector3 Actors = new(0, 60, 3.1f);
    public static readonly Vector3 Areas = new(-60, -40, 3.1f);
}
