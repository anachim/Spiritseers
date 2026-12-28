namespace Spiritseers.Simulation;

/// <summary>Orders, routes and steps. Units are always processed in index order.</summary>
internal sealed class Movement
{
    private const int Speed = 200;
    private const int BodySize = 820;
    private const int LookAhead = 5;
    private const int RoutesPerTick = 4;
    private const int RetryTicks = 20;
    private const int EscapeRange = 16;

    internal sealed class Order
    {
        public required int Id;

        /// <summary>First order of the group. Survives rebuilt routes, so members still recognise each other.</summary>
        public required int Group;
        public required int Wanted;
        /// <summary>Missing until the order gets its turn: routes are worked out a few per tick.</summary>
        public FlowField? Field;
        public required int GroupSize;
        public int Members;
        public int RetryAt;
        public bool Stale;

        /// <summary>Ground changed while the wanted goal was out of reach: worth another look.</summary>
        public bool Reconsider;
    }

    private readonly World _world;
    private readonly RegionMap _regions;
    private readonly PathFinder _paths;
    private readonly Units _units;

    // Sorted, so walking through it never depends on hashing.
    private readonly SortedDictionary<int, Order> _orders = [];
    private readonly int[] _first;
    private readonly int _buckets;
    private int[] _next = [];
    private int _nextOrder;

    public Movement(World world, Units units)
    {
        _world = world;
        _units = units;
        _regions = new RegionMap(world);
        _paths = new PathFinder(world, _regions);
        _buckets = world.Size / 2;
        _first = new int[_buckets * _buckets];
    }

    public RegionMap Regions => _regions;
    public IReadOnlyDictionary<int, Order> Orders => _orders;
    public int NextOrder => _nextOrder;
    public long FieldsBuilt { get; private set; }

    /// <summary>Reacts to new heights and water: updates regions and flags only the routes that cross them.</summary>
    public void GroundChanged(List<int> cells, int tick)
    {
        if (cells.Count == 0) return;
        var chunks = new SortedSet<int>();
        foreach (int cell in cells)
        {
            _regions.MarkCell(cell);
            chunks.Add(_world.ChunkOf(cell));
        }
        _regions.Refresh();
        foreach (var order in _orders.Values)
        {
            if (order.Field == null) continue;
            if (chunks.Any(order.Field.Covers)) order.Stale = true;
            else if (order.Field.Goal != order.Wanted) order.Reconsider = true;
        }
    }

    /// <summary>Takes an order. The group sets off as soon as its route is ready.</summary>
    public void Send(List<int> units, int goal)
    {
        foreach (int unit in units) Leave(unit);
        if (units.Count == 0) return;
        var order = new Order { Id = _nextOrder, Group = _nextOrder, Wanted = goal, GroupSize = units.Count, Members = units.Count, Stale = true };
        _nextOrder++;
        _orders.Add(order.Id, order);
        foreach (int unit in units) _units.Orders[unit] = order.Id;
    }

    private void Route(List<int> units, Order previous, int tick)
    {
        int goal = previous.Wanted;
        // Walkers cut off from each other need separate routes.
        var waiting = units;
        foreach (int unit in units) Leave(unit);
        while (waiting.Count > 0)
        {
            _paths.Flood(_regions.RegionOf(_world.CellAt(_units.Positions[waiting[0]])));
            int target = _paths.NearestReached(goal);
            var group = new List<int>();
            var rest = new List<int>();
            foreach (int unit in waiting)
                (_paths.Reached(_world.CellAt(_units.Positions[unit])) ? group : rest).Add(unit);
            var cells = group.ConvertAll(u => _world.CellAt(_units.Positions[u]));
            var order = new Order
            {
                Id = _nextOrder,
                Group = previous.Group,
                Wanted = goal,
                Field = _paths.Build(target, cells),
                GroupSize = previous.Field == null ? group.Count : previous.GroupSize,
                Members = group.Count,
                RetryAt = tick + RetryTicks,
            };
            _nextOrder++;
            FieldsBuilt++;
            _orders.Add(order.Id, order);
            foreach (int unit in group) _units.Orders[unit] = order.Id;
            waiting = rest;
        }
    }

    private void Leave(int unit)
    {
        int id = _units.Orders[unit];
        if (id < 0) return;
        _units.Orders[unit] = -1;
        if (--_orders[id].Members == 0) _orders.Remove(id);
    }

    public void Step(int tick)
    {
        RouteOrders(tick);
        FillBuckets();
        for (int unit = 0; unit < _units.Count; unit++) StepUnit(unit, tick);
    }

    private void RouteOrders(int tick)
    {
        // Moving water can touch a route at every tick, so one order waits a second between routes.
        var stale = _orders.Values.Where(o => (o.Stale || o.Reconsider) && tick >= o.RetryAt).Take(RoutesPerTick).ToArray();
        foreach (var order in stale)
        {
            var members = new List<int>();
            for (int unit = 0; unit < _units.Count; unit++)
                if (_units.Orders[unit] == order.Id) members.Add(unit);
            // Someone in the water has no route yet; keep the order until they climb out.
            var dry = members.Where(u => _regions.RegionOf(_world.CellAt(_units.Positions[u])) >= 0).ToList();
            order.Stale = order.Reconsider = false;
            order.RetryAt = tick + RetryTicks;
            if (dry.Count > 0) Route(dry, order, tick);
        }
    }

    private int BucketOf(Point p, int dx, int dz)
    {
        int x = ((p.X >> (Fixed.Shift + 1)) + dx) & (_buckets - 1);
        int z = ((p.Z >> (Fixed.Shift + 1)) + dz) & (_buckets - 1);
        return z * _buckets + x;
    }

    private void FillBuckets()
    {
        if (_next.Length < _units.Count) _next = new int[_units.Count * 2];
        Array.Fill(_first, -1);
        for (int unit = _units.Count - 1; unit >= 0; unit--)
        {
            int bucket = BucketOf(_units.Positions[unit], 0, 0);
            _next[unit] = _first[bucket];
            _first[bucket] = unit;
        }
    }

    private void StepUnit(int unit, int tick)
    {
        var position = _units.Positions[unit];
        int cell = _world.CellAt(position);
        bool swimming = _world.IsWater(cell);
        int wayX = 0, wayZ = 0;

        var (pushX, pushZ, groupStopped) = Crowd(unit, position);
        if (swimming)
        {
            int shore = NearestShore(cell);
            if (shore >= 0) (wayX, wayZ) = Towards(position, _world.CentreOf(shore), Speed / 2);
        }
        else if (_units.Orders[unit] is >= 0 and var id)
        {
            var order = _orders[id];
            if (order.Field == null)
            {
                // The whole group was in the water at its turn: ask again now that someone is ashore.
                if (tick >= order.RetryAt) order.Stale = true;
                return;
            }
            var goal = _world.CentreOf(order.Field.Goal);
            int left = Fixed.Length(_world.Delta(position.X, goal.X), _world.Delta(position.Z, goal.Z));
            int crowdRadius = Fixed.One + Fixed.Sqrt((long)order.GroupSize * Fixed.One * Fixed.One) * 6 / 10;
            if (left < Fixed.One / 4 || (groupStopped && left < crowdRadius))
            {
                Leave(unit);
                _units.Finished[unit] = order.Group;
            }
            else if (Aim(order.Field, position, cell) is { } aim)
            {
                int pace = Uphill(cell, aim) ? Speed / 2 : Speed;
                (wayX, wayZ) = Towards(position, aim, Math.Min(pace, Math.Max(left, 1)));
            }
            else if (tick >= order.RetryAt)
            {
                // Pushed out of the field: ask for a new one, but not every tick.
                order.Stale = true;
            }
        }

        int x = wayX + pushX, z = wayZ + pushZ;
        int length = Fixed.Length(x, z);
        if (length > Speed)
        {
            x = (int)((long)x * Speed / length);
            z = (int)((long)z * Speed / length);
        }
        if (x == 0 && z == 0) return;
        if (TryMove(unit, position, cell, x, z, swimming)) return;
        // Slide along the obstacle.
        if (x != 0 && TryMove(unit, position, cell, x, 0, swimming)) return;
        if (z != 0) TryMove(unit, position, cell, 0, z, swimming);
    }

    private (int X, int Z, bool GroupStopped) Crowd(int unit, Point position)
    {
        int x = 0, z = 0;
        bool stopped = false;
        int group = _units.Orders[unit] is >= 0 and var id ? _orders[id].Group : -1;
        for (int dz = -1; dz <= 1; dz++)
        for (int dx = -1; dx <= 1; dx++)
            for (int other = _first[BucketOf(position, dx, dz)]; other >= 0; other = _next[other])
            {
                if (other == unit) continue;
                int ax = _world.Delta(_units.Positions[other].X, position.X);
                int az = _world.Delta(_units.Positions[other].Z, position.Z);
                if (Math.Abs(ax) >= BodySize + 200 || Math.Abs(az) >= BodySize + 200) continue;
                int distance = Fixed.Length(ax, az);
                if (group >= 0 && distance < BodySize + 200 && _units.Finished[other] == group && _units.Orders[other] < 0) stopped = true;
                if (distance >= BodySize) continue;
                if (distance == 0)
                {
                    // Same spot: split by index so the two do not mirror each other.
                    ax = unit < other ? 1 : -1;
                    distance = 1;
                }
                int force = (BodySize - distance) / 4;
                x += ax * force / distance;
                z += az * force / distance;
            }
        return (x, z, stopped);
    }

    /// <summary>Furthest of the next few cells that can be walked to in a straight line.</summary>
    private Point? Aim(FlowField field, Point position, int cell)
    {
        if (cell == field.Goal) return _world.CentreOf(cell);
        int next = field.NextFrom(_world, cell);
        if (next < 0) return null;
        var aim = _world.CentreOf(next);
        for (int i = 1; i < LookAhead; i++)
        {
            next = field.NextFrom(_world, next);
            if (next < 0 || !ClearLine(position, _world.CentreOf(next))) break;
            aim = _world.CentreOf(next);
        }
        return aim;
    }

    private bool ClearLine(Point from, Point to)
    {
        int dx = _world.Delta(from.X, to.X), dz = _world.Delta(from.Z, to.Z);
        int steps = Math.Max(Math.Abs(dx), Math.Abs(dz)) * 2 / Fixed.One + 1;
        int cell = _world.CellAt(from);
        for (int i = 1; i <= steps; i++)
        {
            int next = _world.CellAt(_world.Wrap(from.X + dx * i / steps, from.Z + dz * i / steps));
            // Avoid climbs too: the field may be going around one.
            if (!CanCross(cell, next) || _world.Height(next) - _world.Height(cell) > World.GentleClimb) return false;
            cell = next;
        }
        return true;
    }

    private bool CanCross(int from, int to)
    {
        if (from == to) return true;
        int dx = _world.CellDelta(_world.XOf(from), _world.XOf(to));
        int dz = _world.CellDelta(_world.ZOf(from), _world.ZOf(to));
        for (int d = 0; d < 8; d++)
            if (World.Neighbours[d] == (dx, dz)) return _world.StepCost(from, d) != 0;
        return false;
    }

    private bool Uphill(int cell, Point aim)
    {
        var from = _world.CentreOf(cell);
        int dx = Math.Sign(_world.Delta(from.X, aim.X)), dz = Math.Sign(_world.Delta(from.Z, aim.Z));
        int ahead = _world.Index(_world.XOf(cell) + dx, _world.ZOf(cell) + dz);
        return _world.Height(ahead) - _world.Height(cell) > World.GentleClimb;
    }

    private (int X, int Z) Towards(Point from, Point to, int pace)
    {
        int dx = _world.Delta(from.X, to.X), dz = _world.Delta(from.Z, to.Z);
        int length = Fixed.Length(dx, dz);
        if (length <= pace) return (dx, dz);
        return ((int)((long)dx * pace / length), (int)((long)dz * pace / length));
    }

    private bool TryMove(int unit, Point position, int cell, int x, int z, bool swimming)
    {
        var target = _world.Wrap(position.X + x, position.Z + z);
        if (!swimming && !CanCross(cell, _world.CellAt(target))) return false;
        _units.Positions[unit] = target;
        return true;
    }

    private int NearestShore(int cell)
    {
        int best = -1, bestDistance = int.MaxValue;
        for (int dz = -EscapeRange; dz <= EscapeRange; dz++)
        for (int dx = -EscapeRange; dx <= EscapeRange; dx++)
        {
            int distance = dx * dx + dz * dz;
            if (distance >= bestDistance) continue;
            int near = _world.Index(_world.XOf(cell) + dx, _world.ZOf(cell) + dz);
            if (_world.IsWater(near)) continue;
            best = near;
            bestDistance = distance;
        }
        return best;
    }
}
