namespace Spiritseers.Simulation;

/// <summary>Everyone alive, stored by column. An index is a unit's identity.</summary>
public sealed class Units
{
    internal readonly List<Point> Positions = [];
    internal readonly List<byte> Owners = [];

    /// <summary>Order being carried out, or -1 when idle.</summary>
    internal readonly List<int> Orders = [];

    /// <summary>Group whose order was last completed, so latecomers know the group has already stopped here.</summary>
    internal readonly List<int> Finished = [];

    public int Count => Positions.Count;
    public Point Position(int unit) => Positions[unit];
    public int Owner(int unit) => Owners[unit];
    public bool IsIdle(int unit) => Orders[unit] < 0;

    internal int Add(int owner, Point position)
    {
        Positions.Add(position);
        Owners.Add((byte)owner);
        Orders.Add(-1);
        Finished.Add(-1);
        return Positions.Count - 1;
    }
}
