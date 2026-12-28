namespace Spiritseers.Simulation;

/// <summary>Walking cost to one goal, stored only for the chunks a group may cross.</summary>
internal sealed class FlowField(int goal, int[]?[] chunks)
{
    public const int Unknown = int.MaxValue;

    public int Goal { get; } = goal;
    public int CoveredChunks { get; } = chunks.Count(c => c != null);

    public bool Covers(int chunk) => chunks[chunk] != null;

    public int CostAt(World world, int cell)
    {
        var chunk = chunks[world.ChunkOf(cell)];
        return chunk == null ? Unknown : chunk[Local(world, cell)];
    }

    public static int Local(World world, int cell) =>
        ((world.ZOf(cell) & (World.ChunkSize - 1)) << World.ChunkShift) | (world.XOf(cell) & (World.ChunkSize - 1));

    /// <summary>Neighbour to walk to next, or -1 at the goal or outside the field.</summary>
    public int NextFrom(World world, int cell)
    {
        if (cell == Goal) return -1;
        int best = -1;
        long bestCost = Unknown;
        for (int d = 0; d < 8; d++)
        {
            int step = world.StepCost(cell, d);
            if (step == 0) continue;
            var (dx, dz) = World.Neighbours[d];
            int next = world.Index(world.XOf(cell) + dx, world.ZOf(cell) + dz);
            int cost = CostAt(world, next);
            if (cost == Unknown || (long)cost + step >= bestCost) continue;
            bestCost = (long)cost + step;
            best = next;
        }
        return best;
    }
}

/// <summary>Finds routes: first over regions, then cell by cell inside the chosen corridor.</summary>
internal sealed class PathFinder
{
    // Larger than any single step cost, so circular buckets never mix distances.
    private const int Buckets = 32;

    private readonly World _world;
    private readonly RegionMap _regions;
    private readonly int[] _regionStamp, _regionCost, _regionParent, _corridorStamp;
    private readonly PriorityQueue<int, (int Cost, int Region)> _regionQueue = new();
    private readonly List<int>[] _buckets = new List<int>[Buckets];
    private readonly List<int> _reached = [];
    private int _stamp, _corridor;

    public PathFinder(World world, RegionMap regions)
    {
        _world = world;
        _regions = regions;
        _regionStamp = new int[regions.IdLimit];
        _regionCost = new int[regions.IdLimit];
        _regionParent = new int[regions.IdLimit];
        _corridorStamp = new int[regions.IdLimit];
        for (int i = 0; i < Buckets; i++) _buckets[i] = [];
    }

    /// <summary>Marks everything reachable on foot from a region. Query with <see cref="Reached"/>.</summary>
    public void Flood(int region)
    {
        _stamp++;
        _reached.Clear();
        _regionStamp[region] = _stamp;
        _reached.Add(region);
        for (int i = 0; i < _reached.Count; i++)
            foreach (int next in _regions.Links(_reached[i]))
            {
                if (_regionStamp[next] == _stamp) continue;
                _regionStamp[next] = _stamp;
                _reached.Add(next);
            }
    }

    public bool Reached(int cell)
    {
        int region = _regions.RegionOf(cell);
        return region >= 0 && _regionStamp[region] == _stamp;
    }

    /// <summary>Flooded cell closest to the wanted one, found in growing squares.</summary>
    public int NearestReached(int wanted)
    {
        if (Reached(wanted)) return wanted;
        int x = _world.XOf(wanted), z = _world.ZOf(wanted), best = -1;
        long bestDistance = long.MaxValue;
        for (int r = 1; r <= _world.Size / 2; r++)
        {
            // Corners are further away than sides, so keep looking until no closer cell can exist.
            if ((long)r * r > bestDistance) break;
            for (int i = -r; i <= r; i++)
            {
                Consider(i, -r);
                Consider(i, r);
                Consider(-r, i);
                Consider(r, i);
            }
        }
        return best;

        void Consider(int dx, int dz)
        {
            long distance = (long)dx * dx + (long)dz * dz;
            int cell = _world.Index(x + dx, z + dz);
            if (distance > bestDistance || (distance == bestDistance && cell >= best) || !Reached(cell)) return;
            bestDistance = distance;
            best = cell;
        }
    }

    /// <summary>Builds the field for walkers that can all reach the goal.</summary>
    public FlowField Build(int goal, List<int> walkers)
    {
        MarkCorridor(goal, walkers);
        var chunks = new int[]?[_world.Chunks * _world.Chunks];
        Relax(goal, 0);
        for (int cost = 0, idle = 0; idle < Buckets; cost++)
        {
            var bucket = _buckets[cost % Buckets];
            if (bucket.Count == 0) { idle++; continue; }
            idle = 0;
            for (int i = 0; i < bucket.Count; i++)
            {
                int cell = bucket[i];
                if (chunks[_world.ChunkOf(cell)]![FlowField.Local(_world, cell)] != cost) continue;
                int x = _world.XOf(cell), z = _world.ZOf(cell);
                for (int d = 0; d < 8; d++)
                {
                    // Costs run towards the goal, so ask for the step from the neighbour to here.
                    var (dx, dz) = World.Neighbours[d];
                    int from = _world.Index(x - dx, z - dz);
                    int region = _regions.RegionOf(from);
                    if (region < 0 || _corridorStamp[region] != _corridor) continue;
                    int step = _world.StepCost(from, d);
                    if (step != 0) Relax(from, cost + step);
                }
            }
            bucket.Clear();
        }
        return new FlowField(goal, chunks);

        void Relax(int cell, int cost)
        {
            ref var chunk = ref chunks[_world.ChunkOf(cell)];
            if (chunk == null)
            {
                chunk = new int[World.ChunkSize * World.ChunkSize];
                Array.Fill(chunk, FlowField.Unknown);
            }
            ref int known = ref chunk[FlowField.Local(_world, cell)];
            if (cost >= known) return;
            known = cost;
            _buckets[cost % Buckets].Add(cell);
        }
    }

    private void MarkCorridor(int goal, List<int> walkers)
    {
        _stamp++;
        _corridor++;
        int start = _regions.RegionOf(goal);
        var waiting = new HashSet<int>();
        foreach (int cell in walkers) waiting.Add(_regions.RegionOf(cell));
        var ends = waiting.Order().ToArray();

        _regionQueue.Clear();
        Visit(start, 0, -1);
        while (waiting.Count > 0 && _regionQueue.TryDequeue(out int region, out var key))
        {
            if (key.Cost != _regionCost[region]) continue;
            waiting.Remove(region);
            int centre = _regions.CentreOf(region);
            foreach (int next in _regions.Links(region))
                Visit(next, key.Cost + Distance(centre, _regions.CentreOf(next)), region);
        }
        foreach (int end in ends)
            for (int r = end; r >= 0 && _regionStamp[r] == _stamp; r = _regionParent[r])
            {
                _corridorStamp[r] = _corridor;
                // One region of slack on each side lets the exact search straighten the route.
                foreach (int side in _regions.Links(r)) _corridorStamp[side] = _corridor;
            }

        void Visit(int region, int cost, int parent)
        {
            if (_regionStamp[region] == _stamp && cost >= _regionCost[region]) return;
            _regionStamp[region] = _stamp;
            _regionCost[region] = cost;
            _regionParent[region] = parent;
            _regionQueue.Enqueue(region, (cost, region));
        }
    }

    private int Distance(int a, int b)
    {
        int dx = Math.Abs(_world.CellDelta(_world.XOf(a), _world.XOf(b)));
        int dz = Math.Abs(_world.CellDelta(_world.ZOf(a), _world.ZOf(b)));
        return World.StraightCost * Math.Max(dx, dz) + (World.DiagonalCost - World.StraightCost) * Math.Min(dx, dz) + 1;
    }
}
