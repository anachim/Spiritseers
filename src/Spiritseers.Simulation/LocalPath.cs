namespace Spiritseers.Simulation;

/// <summary>Short routes for one person, such as a worker's round trips. Groups use <see cref="PathFinder"/>.</summary>
internal sealed class LocalPath(World world)
{
    private readonly int[] _cost = new int[world.CellCount], _parent = new int[world.CellCount], _stamp = new int[world.CellCount];
    private readonly PriorityQueue<int, (int Estimate, int Cell)> _open = new();
    private int _search;

    /// <summary>Cells from the start to within reach of the goal, or null when there is no way nearby.</summary>
    public int[]? Find(int from, int goal, int reach)
    {
        _search++;
        _open.Clear();
        Visit(from, 0, -1);
        for (int visited = 0; visited < world.Rules.Engine.WorkerRouteCells && _open.TryDequeue(out int cell, out var key);)
        {
            if (key.Estimate != _cost[cell] + Estimate(cell)) continue;
            if (world.Spacing(cell, goal) <= reach) return Trace(cell);
            visited++;
            for (int d = 0; d < 8; d++)
            {
                int step = world.StepCost(cell, d);
                if (step == 0) continue;
                var (dx, dz) = World.Neighbours[d];
                Visit(world.Index(world.XOf(cell) + dx, world.ZOf(cell) + dz), _cost[cell] + step, cell);
            }
        }
        return null;

        void Visit(int cell, int cost, int parent)
        {
            if (_stamp[cell] == _search && cost >= _cost[cell]) return;
            (_stamp[cell], _cost[cell], _parent[cell]) = (_search, cost, parent);
            _open.Enqueue(cell, (cost + Estimate(cell), cell));
        }

        int Estimate(int cell)
        {
            int dx = Math.Max(0, Math.Abs(world.CellDelta(world.XOf(cell), world.XOf(goal))) - reach);
            int dz = Math.Max(0, Math.Abs(world.CellDelta(world.ZOf(cell), world.ZOf(goal))) - reach);
            return World.StraightCost * Math.Max(dx, dz) + (World.DiagonalCost - World.StraightCost) * Math.Min(dx, dz);
        }
    }

    private int[] Trace(int end)
    {
        var cells = new List<int>();
        for (int cell = end; cell >= 0; cell = _parent[cell]) cells.Add(cell);
        cells.Reverse();
        return cells.ToArray();
    }
}
