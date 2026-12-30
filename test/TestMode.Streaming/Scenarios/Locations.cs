using System.Numerics;

namespace TestMode.Streaming.Scenarios;

/// <summary>The places of the scenarios, on the airport of San Fierro.</summary>
internal static class Locations
{
    public static readonly Vector3 Lobby = new(-1300, -150, 14.1f);
    public static readonly Vector3 Forest = Lobby + new Vector3(-200, 150, 0);
    public static readonly Vector3 Gate = Lobby + new Vector3(40, 0, 0);
    public static readonly Vector3 Actors = Lobby + new Vector3(0, 60, 0);
    public static readonly Vector3 House = Lobby + new Vector3(20, -45, 0);
    public static readonly Vector3 Worlds = Lobby + new Vector3(20, 25, 0);
    public static readonly Vector3 Areas = Lobby + new Vector3(-60, -40, 0);
}
