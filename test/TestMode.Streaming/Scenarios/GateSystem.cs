using System.Numerics;
using SampSharp.Entities;
using SampSharp.Entities.SAMP;
using SampSharp.Entities.Extensions.Streaming;

namespace TestMode.Streaming.Scenarios;

public class GateSystem : ISystem
{
    private static readonly Vector3 Closed = Locations.Gate + new Vector3(0, 0, 2);
    private static readonly Vector3 Open = Locations.Gate - new Vector3(0, 0, 4);

    private DynamicObject? _gate;
    private DynamicArea? _trigger;

    [Event]
    public void OnGameModeInit(IDynamicObjectService objects, IDynamicAreaService areas)
    {
        _gate = objects.CreateObject(980, Closed, Vector3.Zero, virtualWorld: 0);
        _trigger = areas.CreateCircle(new Vector2(Locations.Gate.X, Locations.Gate.Y), 12, virtualWorld: 0);

        var sign = objects.CreateObject(19353, Locations.Gate + new Vector3(9, 0, 2), new Vector3(0, 0, 90), virtualWorld: 0);
        sign.SetMaterialText(0, "STREAMED\nGATE", ObjectMaterialSize.X256X128, "Arial", 36, true, Color.White, Color.Black,
            ObjectMaterialTextAlign.Center);
    }

    [Event]
    public void OnPlayerEnterDynamicArea(Player player, DynamicArea area)
    {
        if (area == _trigger)
        {
            _gate!.Move(Open, 4);
        }
    }

    [Event]
    public void OnPlayerLeaveDynamicArea(Player player, DynamicArea area, IDynamicAreaService areas)
    {
        if (area == _trigger && areas.GetPlayers(area).Count == 0)
        {
            _gate!.Move(Closed, 4);
        }
    }

    [Event]
    public void OnDynamicObjectMoved(DynamicObject dynamicObject, IWorldService world)
    {
        if (dynamicObject == _gate)
        {
            world.SendClientMessage(_gate.Position == Open ? "The gate is open." : "The gate is closed.");
        }
    }
}
