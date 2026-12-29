namespace Spiritseers.Simulation;

/// <summary>What one tribe owns. Its people are run by <see cref="Labour"/>.</summary>
public sealed class Village(VillageRules rules)
{
    private readonly int[] _stock = [rules.StartFood, rules.StartWood, rules.StartStone];

    public int Stock(Resource resource) => _stock[(int)resource];

    public int People { get; internal set; }

    /// <summary>How many people the finished buildings can house.</summary>
    public int Places { get; internal set; }

    internal void Add(Resource resource, int amount) => _stock[(int)resource] += amount;

    internal int Take(Resource resource, int most)
    {
        int taken = Math.Clamp(most, 0, _stock[(int)resource]);
        _stock[(int)resource] -= taken;
        return taken;
    }
}
