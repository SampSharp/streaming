using System.Numerics;
using SampSharp.Entities;
using SampSharp.Entities.Extensions.Streaming;

namespace TestMode.Streaming.Scenarios;

public class ForestSystem : ISystem
{
    private const int Size = 50;
    private const float Spacing = 6;

    [Event]
    public void OnGameModeInit(IDynamicObjectService objects)
    {
        var origin = Locations.Forest - new Vector3(Size * Spacing / 2, Size * Spacing / 2, 3);

        for (var x = 0; x < Size; x++)
        {
            for (var y = 0; y < Size; y++)
            {
                objects.CreateObject(1271, origin + new Vector3(x * Spacing, y * Spacing, 2.5f), Vector3.Zero, streamDistance: 150);
            }
        }

        // Stays visible from far away, even though hundreds of boxes are nearer.
        var beacon = objects.CreateObject(19296, Locations.Forest + new Vector3(0, 0, 15), Vector3.Zero, streamDistance: 600);
        beacon.Priority = 1;
    }
}
