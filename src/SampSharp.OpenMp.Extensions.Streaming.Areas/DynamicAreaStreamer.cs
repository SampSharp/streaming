using System.Numerics;
using Microsoft.Extensions.Options;

namespace SampSharp.Entities.SAMP.Streaming;

internal sealed class DynamicAreaStreamer : PlayerStreamLayer<DynamicArea, DynamicArea>, IDynamicAreaService
{
    // How far around a player areas are kept for the checks on player updates. They are looked up again when the player
    // has moved further than this.
    private const float NearbyMargin = 30;

    private readonly Dictionary<Player, Nearby> _nearby = [];
    private readonly IEntityManager _entityManager;
    private readonly IEventDispatcher _eventDispatcher;

    public DynamicAreaStreamer(IEntityManager entityManager, IEventDispatcher eventDispatcher, IOptions<StreamingOptions> options)
        : base(options.Value, eventDispatcher)
    {
        _entityManager = entityManager;
        _eventDispatcher = eventDispatcher;

        // A change of an area near a player changes what is checked on its updates.
        ChangeMargin = NearbyMargin;
    }

    // Areas are exact.
    protected override float StreamOutMargin => 0;
    protected override float IdleTolerance => 0;

    // Nothing is created for an area.
    protected override int MaxStreamInsPerUpdate => int.MaxValue;

    public DynamicCircle CreateCircle(Vector2 center, float radius, int virtualWorld = -1, int interior = -1, EntityId parent = default)
    {
        return Add(new DynamicCircle(center, radius), virtualWorld, interior, parent);
    }

    public DynamicSphere CreateSphere(Vector3 center, float radius, int virtualWorld = -1, int interior = -1, EntityId parent = default)
    {
        return Add(new DynamicSphere(center, radius), virtualWorld, interior, parent);
    }

    public DynamicCylinder CreateCylinder(Vector2 center, float radius, float minZ, float maxZ, int virtualWorld = -1,
        int interior = -1, EntityId parent = default)
    {
        return Add(new DynamicCylinder(center, radius, minZ, maxZ), virtualWorld, interior, parent);
    }

    public DynamicRectangle CreateRectangle(Vector2 min, Vector2 max, int virtualWorld = -1, int interior = -1, EntityId parent = default)
    {
        return Add(new DynamicRectangle(min, max), virtualWorld, interior, parent);
    }

    public DynamicCuboid CreateCuboid(Vector3 min, Vector3 max, int virtualWorld = -1, int interior = -1, EntityId parent = default)
    {
        return Add(new DynamicCuboid(min, max), virtualWorld, interior, parent);
    }

    public DynamicPolygon CreatePolygon(IEnumerable<Vector2> points, float minZ = float.NegativeInfinity,
        float maxZ = float.PositiveInfinity, int virtualWorld = -1, int interior = -1, EntityId parent = default)
    {
        ArgumentNullException.ThrowIfNull(points);
        return Add(new DynamicPolygon(points.ToArray(), minZ, maxZ), virtualWorld, interior, parent);
    }

    public override void UpdatePlayer(Player player, in StreamObserver observer)
    {
        ArgumentNullException.ThrowIfNull(player);

        if (!_nearby.TryGetValue(player, out var nearby))
        {
            _nearby[player] = nearby = new Nearby();
        }

        // Before the update, so an event handler which removes the player also removes this.
        FindNearby(nearby, observer.Position);
        base.UpdatePlayer(player, observer);
    }

    public override void RemovePlayer(Player player)
    {
        ArgumentNullException.ThrowIfNull(player);

        _nearby.Remove(player);
        base.RemovePlayer(player);
    }

    // Raises the enter and leave events of a player which moved. Only the areas which were near the player are checked.
    public void CheckNearby(Player player)
    {
        if (!_nearby.TryGetValue(player, out var nearby))
        {
            return;
        }

        var observer = StreamObserver.FromPlayer(player);
        var point = observer.Position;
        if (Vector2.DistanceSquared(new Vector2(point.X, point.Y), nearby.Center) > NearbyMargin * NearbyMargin)
        {
            FindNearby(nearby, point);
        }

        foreach (var area in nearby.Areas)
        {
            var inside = area.Contains(point);
            if (inside != IsStreamedIn(player, area) && Index.Contains(area) && (!inside || IsAvailable(player, area, observer)))
            {
                // The full update raises the events. It changes the list, so stop here.
                UpdatePlayer(player, observer);
                return;
            }
        }
    }

    public bool IsPlayerInArea(Player player, DynamicArea area)
    {
        return IsStreamedIn(player, area);
    }

    public IReadOnlyCollection<DynamicArea> GetAreas(Player player)
    {
        return GetStreamed(player);
    }

    public IReadOnlyCollection<Player> GetPlayers(DynamicArea area)
    {
        return GetViewers(area).Select(x => x.Player).ToArray();
    }

    protected override Vector3 GetQueryPoint(in StreamObserver observer)
    {
        return observer.Position;
    }

    protected override bool TryGetDistance(DynamicArea item, in StreamObserver observer, bool isStreamedIn, out float distance)
    {
        distance = 0;
        return item.Contains(observer.Position);
    }

    protected override DynamicArea StreamIn(Player player, DynamicArea item)
    {
        return item;
    }

    protected override void StreamOut(Player player, DynamicArea item, DynamicArea handle)
    {
        // There is nothing to destroy. The leave event is raised in OnStreamedOut, which only happens when a player
        // leaves the area.
    }

    protected override void OnStreamedIn(Player player, DynamicArea item)
    {
        _eventDispatcher.Invoke("OnPlayerEnterDynamicArea", player.Entity, item.Entity);
    }

    protected override void OnStreamedOut(Player player, DynamicArea item)
    {
        _eventDispatcher.Invoke("OnPlayerLeaveDynamicArea", player.Entity, item.Entity);
    }

    private void FindNearby(Nearby nearby, Vector3 point)
    {
        nearby.Center = new Vector2(point.X, point.Y);
        nearby.Areas.Clear();
        Index.Query(point, NearbyMargin, nearby.Areas);
    }

    private T Add<T>(T area, int virtualWorld, int interior, EntityId parent) where T : DynamicArea
    {
        area.VirtualWorld = virtualWorld;
        area.Interior = interior;
        _entityManager.AddComponent(EntityId.NewEntityId(), parent, area);
        Index.Add(area);
        return area;
    }

    private sealed class Nearby
    {
        public Vector2 Center { get; set; }
        public List<DynamicArea> Areas { get; } = [];
    }
}
