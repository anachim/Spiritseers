namespace Spiritseers.Simulation;

/// <summary>
/// A straight way cut into a slope, from its foot until it comes out on top. It only takes ground away:
/// where the ground is already lower than the way, nothing is added.
/// </summary>
public sealed class Digging
{
    private readonly World _world;
    private readonly DigRules _rules;
    private readonly int _foot, _dx, _dz;

    /// <summary>What the ground was before the work, row by row.</summary>
    private readonly int[] _before;

    private Digging(World world, DigRules rules, int foot, (int X, int Z) towards, int rows)
    {
        (_world, _rules, _foot, _dx, _dz, Rows) = (world, rules, foot, towards.X, towards.Z, rows);
        Cells = Enumerable.Range(1, rows).SelectMany(Row).ToArray();
        _before = Cells.Select(c => world.Height(c)).ToArray();
        Bottom = world.Height(foot);
    }

    public int Foot => _foot;

    /// <summary>Rows to dig, and how many are finished.</summary>
    public int Rows { get; }
    public int Dug { get; internal set; }

    /// <summary>Everything that gets dug, from the foot to the top.</summary>
    public IReadOnlyList<int> Cells { get; }

    /// <summary>First cell beyond the way.</summary>
    public int Top => Along(Rows + 1);

    /// <summary>Where people work: the last row that is finished.</summary>
    internal int Front => Along(Math.Min(Dug, Rows - 1));

    internal int[] Before => _before;

    /// <summary>Height of the foot when the work began.</summary>
    internal int Bottom { get; set; }

    /// <summary>Whether people can still walk from the foot to where they dig. The ground may have changed meanwhile.</summary>
    internal bool IsOpen
    {
        get
        {
            for (int row = 0; row <= Dug; row++) if (_world.IsBlocked(Along(row))) return false;
            for (int row = 1; row <= Dug; row++)
                if (Math.Abs(_world.Height(Along(row)) - _world.Height(Along(row - 1))) > _world.Rules.Movement.SteepestClimbDecimetres) return false;
            return true;
        }
    }

    private int Width => _rules.HalfWidth * 2 + 1;
    private int Along(int row, int side = 0) => _world.Index(_world.XOf(_foot) + _dx * row - _dz * side, _world.ZOf(_foot) + _dz * row + _dx * side);
    private IEnumerable<int> Row(int row) => Enumerable.Range(-_rules.HalfWidth, Width).Select(side => Along(row, side));

    /// <summary>
    /// The way for a click on or near a slope that is too steep to climb, or null when there is none to dig.
    /// It heads for the side where the ground rises most.
    /// </summary>
    public static Digging? Plan(World world, DigRules rules, int cell)
    {
        int steepest = world.Rules.Movement.SteepestClimbDecimetres;
        int On(int from, (int X, int Z) d, int steps) => world.Index(world.XOf(from) + d.X * steps, world.ZOf(from) + d.Z * steps);
        int Rise((int X, int Z) d) => world.Height(On(cell, d, rules.AimCells)) - world.Height(On(cell, d, -rules.AimCells));
        // On equal terms the first one wins, the same on every computer.
        var towards = World.Neighbours[0];
        for (int i = 1; i < 4; i++) if (Rise(World.Neighbours[i]) > Rise(towards)) towards = World.Neighbours[i];
        int Step(int from) => world.Height(On(from, towards, 1)) - world.Height(from);

        int foot = cell;
        // Down to the foot when the click was on the slope itself, or on to it when it was in front.
        for (int i = 0; i < rules.MostRows && Step(On(foot, towards, -1)) > steepest; i++) foot = On(foot, towards, -1);
        for (int i = 0; i < rules.AimCells && Math.Abs(Step(foot)) <= steepest; i++) foot = On(foot, towards, 1);
        if (Step(foot) <= steepest) return null;

        int most = Math.Min(rules.MostRows, world.Size / 2);
        for (int row = 1; row <= most + 1; row++)
        {
            int floor = world.Height(foot) + row * rules.SlopeDecimetres, ground = world.Height(On(foot, towards, row));
            if (ground > floor) continue;
            // It must come out where people can walk on, not over a drop.
            int last = floor - rules.SlopeDecimetres;
            return Math.Abs(ground - last) <= steepest ? new Digging(world, rules, foot, towards, row - 1) : null;
        }
        return null;
    }

    /// <summary>
    /// Lowers the ground as far as the work done allows, one row after the other. Earth that somebody put back on
    /// the finished rows is taken away again.
    /// </summary>
    internal void Advance(int work, int allWork)
    {
        // A row takes as much work as another, so in these units each one is worth the whole work.
        long progress = (long)Math.Min(work, allWork) * Rows;
        for (int row = 0; row < Rows && progress > (long)row * allWork; row++)
        {
            long share = Math.Min(allWork, progress - (long)row * allWork);
            int floor = Bottom + (row + 1) * _rules.SlopeDecimetres;
            for (int i = row * Width; i < (row + 1) * Width; i++)
            {
                int target = _before[i] - (int)(Math.Max(0, _before[i] - floor) * share / allWork);
                if (_world.Height(Cells[i]) > target) _world.SetHeight(Cells[i], target);
            }
            if (share == allWork) Dug = Math.Max(Dug, row + 1);
        }
    }
}
