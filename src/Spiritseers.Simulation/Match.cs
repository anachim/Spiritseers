using System.Runtime.InteropServices;

namespace Spiritseers.Simulation;

/// <summary>Everything needed to start the same match on every computer.</summary>
public sealed record MatchSetup(ulong Seed, int SizeLog2 = 9, int UnitsPerPlayer = 5, int Springs = 0);

/// <summary>The rules of the game. Same setup and same commands always give the same state.</summary>
public sealed class Match
{
    public const int TicksPerSecond = 20;

    private readonly Movement _movement;

    public Match(MatchSetup setup)
    {
        Setup = setup;
        World = new World(setup.SizeLog2);
        MapGenerator.Fill(World, setup.Seed);
        MapGenerator.AddRivers(World, setup.Springs);
        Random = new DeterministicRandom(setup.Seed);
        var starts = MapGenerator.Starts(World.Size);
        for (int player = 0; player < starts.Length; player++)
        for (int i = 0; i < setup.UnitsPerPlayer; i++)
        {
            int side = Fixed.Sqrt(setup.UnitsPerPlayer - 1) + 1;
            Units.Add(player, World.Wrap(
                (starts[player].X + i % side - side / 2) * Fixed.One,
                (starts[player].Z + i / side - side / 2) * Fixed.One));
        }
        _movement = new Movement(World, Units);
    }

    public MatchSetup Setup { get; }
    public World World { get; }
    public Units Units { get; } = new();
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
                    var units = command.Units
                        .Where(u => u >= 0 && u < Units.Count && Units.Owner(u) == command.Player)
                        .Distinct().Order().ToList();
                    _movement.Send(units, World.Index(command.X, command.Z));
                    break;
            }
        }
        World.Water.Step();
        ApplyGround();
        _movement.Step(Tick);
        Tick++;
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
        return hash;

        void Add(ulong value) => hash = DeterministicRandom.Mix(hash ^ value) + 0x9E3779B97F4A7C15;
        static ReadOnlySpan<ulong> Words(ReadOnlySpan<byte> bytes) => MemoryMarshal.Cast<byte, ulong>(bytes);
    }
}
