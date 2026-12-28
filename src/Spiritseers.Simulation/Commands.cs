namespace Spiritseers.Simulation;

public enum CommandKind : byte
{
    Move = 1,
    Reshape = 2,
    Spring = 3,
}

/// <summary>What a player asked for. The only thing that ever travels over the network.</summary>
public sealed record Command
{
    public const int MaxUnits = 10_000;

    public required CommandKind Kind { get; init; }
    public required byte Player { get; init; }
    public required int X { get; init; }
    public required int Z { get; init; }
    public int Radius { get; init; }
    public int Amount { get; init; }
    public IReadOnlyList<int> Units { get; init; } = [];

    public static Command Move(int player, IEnumerable<int> units, int x, int z) =>
        new() { Kind = CommandKind.Move, Player = (byte)player, X = x, Z = z, Units = units.ToArray() };

    /// <summary>Raises or lowers terrain, in decimetres.</summary>
    public static Command Reshape(int player, int x, int z, int radius, int amount) =>
        new() { Kind = CommandKind.Reshape, Player = (byte)player, X = x, Z = z, Radius = radius, Amount = amount };

    public static Command Spring(int player, int x, int z) =>
        new() { Kind = CommandKind.Spring, Player = (byte)player, X = x, Z = z };

    internal void Write(BinaryWriter writer)
    {
        writer.Write((byte)Kind);
        writer.Write(Player);
        writer.Write(X);
        writer.Write(Z);
        writer.Write(Radius);
        writer.Write(Amount);
        writer.Write(Units.Count);
        foreach (int unit in Units) writer.Write(unit);
    }

    internal static Command Read(BinaryReader reader)
    {
        var kind = (CommandKind)reader.ReadByte();
        if (!Enum.IsDefined(kind)) throw new InvalidDataException($"Unknown command {kind}.");
        byte player = reader.ReadByte();
        int x = reader.ReadInt32(), z = reader.ReadInt32(), radius = reader.ReadInt32(), amount = reader.ReadInt32();
        int count = reader.ReadInt32();
        if (count is < 0 or > MaxUnits) throw new InvalidDataException($"A command cannot hold {count} units.");
        var units = new int[count];
        for (int i = 0; i < count; i++) units[i] = reader.ReadInt32();
        return new Command { Kind = kind, Player = player, X = x, Z = z, Radius = radius, Amount = amount, Units = units };
    }
}
