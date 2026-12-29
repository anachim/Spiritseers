using System.Runtime.InteropServices;

namespace Spiritseers.Simulation;

/// <summary>Everything needed to start the same match on every computer.</summary>
public sealed record MatchSetup(ulong Seed, int SizeLog2, int UnitsPerPlayer, int Springs = 0, bool Villages = false);

/// <summary>The rules of the game. Same setup and same commands always give the same state.</summary>
public sealed class Match
{
    public const int TicksPerSecond = 20;

    private readonly Movement _movement;
    private readonly Labour? _labour;
    private readonly Village[] _villages;

    public Match(MatchSetup setup, Rules rules)
    {
        Rules = rules;
        Setup = setup;
        World = new World(setup.SizeLog2, rules);
        MapGenerator.Fill(World, setup.Seed);
        MapGenerator.AddRivers(World, setup.Springs);
        Random = new DeterministicRandom(setup.Seed);
        var starts = MapGenerator.Starts(World.Size);
        Sources = new Sources(World);
        Buildings = new Buildings(World, Sources, rules.Village);
        _villages = setup.Villages ? starts.Select(_ => new Village(rules.Village)).ToArray() : [];
        if (setup.Villages) MapGenerator.AddSources(World, Sources, setup.Seed);
        for (int player = 0; player < starts.Length; player++)
        for (int i = 0; i < setup.UnitsPerPlayer; i++)
        {
            int side = Fixed.Sqrt(setup.UnitsPerPlayer - 1) + 1;
            Units.Add(player, World.Wrap(
                (starts[player].X + i % side - side / 2) * Fixed.One,
                (starts[player].Z + i / side - side / 2 + (setup.Villages ? side / 2 + rules.Village.StartPeopleDistance : 0)) * Fixed.One));
        }
        for (int player = 0; player < _villages.Length; player++)
        {
            // Everybody starts with one finished building.
            var first = Buildings.Place(rules.Building(rules.Village.StartBuilding), player, World.Index(starts[player].X, starts[player].Z));
            (first.Wood, first.Work) = (first.Type.Wood, first.Type.BuildTicks);
        }
        World.Changes.Clear();
        _movement = new Movement(World, Units);
        if (setup.Villages) _labour = new Labour(World, Units, _movement, Sources, Buildings, _villages, rules);
    }

    public MatchSetup Setup { get; }
    public Rules Rules { get; }
    public World World { get; }
    public Units Units { get; } = new();
    public Sources Sources { get; }
    public Buildings Buildings { get; }
    public Flags Flags => Buildings.Flags;

    /// <summary>One per player, or none when the match is only terrain and units.</summary>
    public IReadOnlyList<Village> Villages => _villages;

    /// <summary>What each unit is doing, by unit index. Empty without villages.</summary>
    public IReadOnlyList<Worker> Workers => _labour?.Workers ?? [];

    public int Tick { get; private set; }
    internal DeterministicRandom Random { get; }
    internal Movement Movement => _movement;

    /// <summary>Advances one tick. Commands must come in the same order on every computer.</summary>
    public void Step(IReadOnlyList<Command> commands)
    {
        foreach (var command in commands)
        {
            switch (command.Kind)
            {
                case CommandKind.Reshape:
                    World.Reshape(command.X, command.Z, command.Radius, command.Amount);
                    ApplyGround();
                    break;
                case CommandKind.Spring:
                    World.Water.AddSpring(World.Index(command.X, command.Z));
                    break;
                case CommandKind.Move:
                    var walkers = OwnUnits(command);
                    foreach (int unit in walkers) _labour?.Interrupt(unit);
                    _movement.Send(walkers, World.Index(command.X, command.Z));
                    break;
                default:
                    if (_labour != null && command.Player < _villages.Length) Manage(command, _labour, _villages[command.Player]);
                    break;
            }
        }
        World.Water.Step();
        if (_labour != null && Tick % TicksPerSecond == 0)
        {
            Buildings.Dig();
            Buildings.CheckGround();
        }
        ApplyGround();
        if (_labour != null) Live(_labour);
        _movement.Step(Tick);
        Tick++;
    }

    /// <summary>Whether there is room for a building, and whoever has to dig can get there.</summary>
    public bool CanBuild(int player, BuildingType type, int cell) => Buildings.CanPlace(type, cell)
        && (type.Digs is not { } digs || _movement.CanReach(Digging.Plan(World, digs, cell)!.Foot, player));

    private List<int> OwnUnits(Command command) => command.Units
        .Where(u => u >= 0 && u < Units.Count && Units.Owner(u) == command.Player)
        .Distinct().Order().ToList();

    private void Manage(Command command, Labour labour, Village village)
    {
        int cell = World.Index(command.X, command.Z);
        switch (command.Kind)
        {
            case CommandKind.Work:
                labour.Assign(OwnUnits(command), cell);
                break;
            case CommandKind.Build when command.Choice < Rules.Buildings.Count && CanBuild(command.Player, Rules.Buildings[command.Choice], cell):
                Buildings.Place(Rules.Buildings[command.Choice], command.Player, cell);
                ApplyGround();
                break;
            case CommandKind.Demolish when Buildings.At(cell) is { } building && building.Owner == command.Player:
                // An unfinished site gives everything back, a finished building only a part.
                village.Add(Resource.Wood, building.IsSite ? building.Wood : building.Wood * Rules.Village.DemolishReturnPercent / 100);
                village.Add(Resource.Food, building.Food);
                Buildings.Remove(building);
                ApplyGround();
                break;
            case CommandKind.ChooseFlag when Buildings.At(cell) is { Type.SendsPeople: true } home && home.Owner == command.Player && command.Amount < World.CellCount:
                Flags.Choose(home, command.Amount < 0 ? null : Flags.Plant(command.Amount, command.Player));
                break;
            case CommandKind.PlantFlag:
                Flags.Plant(cell, command.Player);
                break;
            case CommandKind.MoveFlag when Flags.At(cell, command.Player) is { } flag && command.Amount < World.CellCount:
                if (command.Amount < 0) Flags.Remove(flag);
                else Flags.Move(flag, command.Amount);
                break;
        }
    }

    private void Live(Labour labour)
    {
        Sources.Grow(Tick);
        labour.Step(Tick);
        var born = new List<(int Unit, Flag? Flag)>();
        foreach (var house in labour.Births)
        {
            int door = _movement.NearestFree(house.Cell);
            if (door >= 0) born.Add((Units.Add(house.Owner, World.CentreOf(door)), house.Flag));
        }
        if (born.Count > 0) labour.AddNewcomers();
        foreach (var (unit, flag) in born)
        {
            if (flag == null) continue;
            if (labour.JobAt(flag.Cell, flag.Owner) != Job.None) labour.Assign([unit], flag.Cell);
            else _movement.Send([unit], flag.Cell);
        }
    }

    private void ApplyGround()
    {
        _movement.GroundChanged(World.Changes, Tick);
        World.Changes.Clear();
    }

    /// <summary>Digest of the whole state. Two computers that disagree have diverged.</summary>
    public ulong Checksum()
    {
        ulong hash = 0xCBF29CE484222325;
        Add((ulong)Tick);
        Add(Random.State);
        foreach (ulong word in Words(MemoryMarshal.AsBytes(World.Heights))) Add(word);
        foreach (ulong word in Words(MemoryMarshal.AsBytes(World.Water.Depths))) Add(word);
        foreach (ulong word in Words(MemoryMarshal.AsBytes(World.Water.EastFlows))) Add(word);
        foreach (ulong word in Words(MemoryMarshal.AsBytes(World.Water.SouthFlows))) Add(word);
        foreach (int spring in World.Water.Springs) Add((ulong)spring);
        // Depth alone does not tell the sea, or a ford between its two thresholds.
        for (int i = 0; i < World.CellCount; i += 32)
        {
            ulong bits = 0;
            for (int j = 0; j < 32; j++)
                bits = bits << 2 | (World.Water.IsSea(i + j) ? 2u : 0u) | (World.Water.IsDeep(i + j) ? 1u : 0u);
            Add(bits);
        }
        Add((ulong)World.Water.Ticks);
        for (int i = 0; i < Units.Count; i++)
        {
            Add((ulong)(uint)Units.Positions[i].X << 32 | (uint)Units.Positions[i].Z);
            Add(Units.Owners[i]);
            Add((ulong)(uint)Units.Orders[i] << 32 | (uint)Units.Finished[i]);
        }
        Add((ulong)_movement.NextOrder);
        foreach (var (id, order) in _movement.Orders)
        {
            Add((ulong)(uint)id << 32 | (uint)order.Wanted);
            Add((ulong)(uint)(order.Field?.Goal ?? -1) << 32 | (uint)order.RetryAt);
            Add((ulong)(uint)order.Group << 32 | (uint)order.GroupSize);
            Add((ulong)(uint)order.Members << 2 | (order.Stale ? 1u : 0u) | (order.Reconsider ? 2u : 0u));
        }
        foreach (var source in Sources.All) Add((ulong)(uint)source.Amount << 32 | (uint)(source.Users ^ source.AvoidUntil << 4));
        foreach (var b in Buildings.All)
        {
            Add((ulong)(uint)b.Cell << 32 | (ulong)(uint)b.Work << 8 | (byte)b.Type.Index);
            Add((ulong)(uint)b.Birth << 32 | (ulong)(uint)b.Wood << 16 | (ulong)(uint)b.Users << 1 | (b.Gone ? 1u : 0u));
            Add((ulong)(uint)b.AvoidUntil << 32 | (uint)b.Owner);
            Add((ulong)(uint)b.Health);
            Add((ulong)(uint)b.Food << 32 | (uint)(b.Flag?.Cell ?? -1));
        }
        foreach (var b in Buildings.All)
        {
            if (b.Gone || b.Digging is not { } way) continue;
            Add((ulong)(uint)way.Top << 32 | (ulong)(uint)way.Rows << 16 | (uint)way.Dug);
            Add((ulong)(uint)way.Bottom);
            foreach (int height in way.Before) Add((ulong)(uint)height);
        }
        foreach (var flag in Flags.All) Add((ulong)(uint)flag.Owner << 32 | (uint)flag.Cell);
        foreach (var village in _villages)
        foreach (var resource in Enum.GetValues<Resource>())
            Add((ulong)(uint)village.Stock(resource));
        for (int i = 0; i < Workers.Count; i++)
        {
            var w = Workers[i];
            Add((ulong)w.Job << 56 | (ulong)w.Chore << 48 | (ulong)w.Carried << 40 | (ulong)(uint)w.Load << 32
                | (ulong)(uint)w.Timer << 8 | (ulong)(uint)w.Slot << 2 | (w.NeedsWay ? 1u : 0u));
            Add((ulong)(uint)w.RestUntil << 32 | (uint)(w.Source?.Cell ?? -1));
            Add((ulong)(uint)(w.Place?.Cell ?? -1) << 32 | (uint)(w.Store?.Cell ?? -1));
            Add((ulong)(uint)w.Spot);
            if (_movement.TripOf(i) is not { } trip) continue;
            Add((ulong)(uint)trip.Goal << 32 | (ulong)(uint)trip.At << 16 | (uint)trip.Cells.Length);
            Add((ulong)(uint)trip.Reach << 32 | (uint)trip.TicksLeft);
        }
        return hash;

        void Add(ulong value) => hash = DeterministicRandom.Mix(hash ^ value) + 0x9E3779B97F4A7C15;
        static ReadOnlySpan<ulong> Words(ReadOnlySpan<byte> bytes) => MemoryMarshal.Cast<byte, ulong>(bytes);
    }
}
