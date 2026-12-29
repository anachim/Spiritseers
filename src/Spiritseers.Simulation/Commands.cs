namespace Spiritseers.Simulation;

public enum CommandKind : byte
{
    Move = 1,
    Reshape = 2,
    Spring = 3,
    Work = 4,
    Build = 5,
    Demolish = 6,
    ChooseFlag = 7,
    PlantFlag = 8,
    MoveFlag = 9,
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

    /// <summary>Kind of building, for the command that needs one.</summary>
    public byte Choice { get; init; }
    public IReadOnlyList<int> Units { get; init; } = [];

    public static Command Move(int player, IEnumerable<int> units, int x, int z) =>
        new() { Kind = CommandKind.Move, Player = (byte)player, X = x, Z = z, Units = units.ToArray() };

    /// <summary>Raises or lowers terrain, in decimetres.</summary>
    public static Command Reshape(int player, int x, int z, int radius, int amount) =>
        new() { Kind = CommandKind.Reshape, Player = (byte)player, X = x, Z = z, Radius = radius, Amount = amount };

    public static Command Spring(int player, int x, int z) =>
        new() { Kind = CommandKind.Spring, Player = (byte)player, X = x, Z = z };

    /// <summary>Gather, farm or build what stands on a cell.</summary>
    public static Command Work(int player, IEnumerable<int> units, int x, int z) =>
        new() { Kind = CommandKind.Work, Player = (byte)player, X = x, Z = z, Units = units.ToArray() };

    public static Command Build(int player, BuildingType type, int x, int z) =>
        new() { Kind = CommandKind.Build, Player = (byte)player, X = x, Z = z, Choice = (byte)type.Index };

    public static Command Demolish(int player, int x, int z) =>
        new() { Kind = CommandKind.Demolish, Player = (byte)player, X = x, Z = z };

    /// <summary>
    /// People coming out of the building on a cell will go to the flag on the target cell, planted now if it is
    /// not there. When the target is negative they stay near.
    /// </summary>
    public static Command ChooseFlag(int player, int x, int z, int target) =>
        new() { Kind = CommandKind.ChooseFlag, Player = (byte)player, X = x, Z = z, Amount = target };

    public static Command PlantFlag(int player, int x, int z) =>
        new() { Kind = CommandKind.PlantFlag, Player = (byte)player, X = x, Z = z };

    /// <summary>Moves the flag on a cell to the target cell, or takes it away when the target is negative.</summary>
    public static Command MoveFlag(int player, int x, int z, int target) =>
        new() { Kind = CommandKind.MoveFlag, Player = (byte)player, X = x, Z = z, Amount = target };

    internal void Write(BinaryWriter writer)
    {
        writer.Write((byte)Kind);
        writer.Write(Player);
        writer.Write(X);
        writer.Write(Z);
        writer.Write(Radius);
        writer.Write(Amount);
        writer.Write(Choice);
        writer.Write(Units.Count);
        foreach (int unit in Units) writer.Write(unit);
    }

    internal static Command Read(BinaryReader reader)
    {
        var kind = (CommandKind)reader.ReadByte();
        if (!Enum.IsDefined(kind)) throw new InvalidDataException($"Unknown command {kind}.");
        byte player = reader.ReadByte();
        int x = reader.ReadInt32(), z = reader.ReadInt32(), radius = reader.ReadInt32(), amount = reader.ReadInt32();
        byte choice = reader.ReadByte();
        int count = reader.ReadInt32();
        if (count is < 0 or > MaxUnits) throw new InvalidDataException($"A command cannot hold {count} units.");
        var units = new int[count];
        for (int i = 0; i < count; i++) units[i] = reader.ReadInt32();
        return new Command { Kind = kind, Player = player, X = x, Z = z, Radius = radius, Amount = amount, Choice = choice, Units = units };
    }
}
