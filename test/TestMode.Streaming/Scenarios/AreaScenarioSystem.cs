using System.Numerics;
using SampSharp.Entities;
using SampSharp.Entities.SAMP;
using SampSharp.Entities.Extensions.Streaming;

namespace TestMode.Streaming.Scenarios;

/// <summary>Holds the name of an area, to show which one was entered.</summary>
public class AreaName(string name) : Component
{
    public string Name { get; } = name;
}

public class AreaScenarioSystem : ISystem
{
    [Event]
    public void OnGameModeInit(IDynamicAreaService areas, IDynamicObjectService objects)
    {
        var center = new Vector2(Locations.Areas.X, Locations.Areas.Y);
        var ground = Locations.Areas.Z - 1;

        Name(areas.CreateCircle(center + new Vector2(-20, 0), 8), "circle");
        Name(areas.CreateSphere(Locations.Areas + new Vector3(0, 20, 0), 8), "sphere");
        Name(areas.CreateRectangle(center + new Vector2(12, -8), center + new Vector2(28, 8)), "rectangle");

        Vector2[] triangle = [center + new Vector2(-8, -28), center + new Vector2(8, -28), center + new Vector2(0, -12)];
        Name(areas.CreatePolygon(triangle), "triangle");

        // Cones mark the outlines.
        for (var i = 0; i < 16; i++)
        {
            var direction = new Vector2(MathF.Cos(i * MathF.Tau / 16), MathF.Sin(i * MathF.Tau / 16)) * 8;
            Mark(objects, center + new Vector2(-20, 0) + direction, ground);
            Mark(objects, center + new Vector2(0, 20) + direction, ground);
        }

        foreach (var corner in (Vector2[])[new(12, -8), new(28, -8), new(28, 8), new(12, 8)])
        {
            Mark(objects, center + corner, ground);
        }

        foreach (var corner in triangle)
        {
            Mark(objects, corner, ground);
        }
    }

    [Event]
    public void OnPlayerEnterDynamicArea(Player player, DynamicArea area)
    {
        if (area.GetComponent<AreaName>() is { } name)
        {
            player.SendClientMessage(Color.LightGreen, $"You entered the {name.Name}.");
        }
    }

    [Event]
    public void OnPlayerLeaveDynamicArea(Player player, DynamicArea area)
    {
        if (area.GetComponent<AreaName>() is { } name)
        {
            player.SendClientMessage(Color.Orange, $"You left the {name.Name}.");
        }
    }

    private static void Name(DynamicArea area, string name)
    {
        area.AddComponent<AreaName>(name);
    }

    private static void Mark(IDynamicObjectService objects, Vector2 position, float z)
    {
        objects.CreateObject(1238, new Vector3(position, z + 0.3f), Vector3.Zero, streamDistance: 100);
    }
}
