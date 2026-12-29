using System.Diagnostics;
using Spiritseers.Simulation;

// Milliseconds per tick on a full-size world. A tick must stay well under 50 ms, and share it with drawing.
const int PerPlayer = 1000;
var rules = Rules.Load(Path.Combine(AppContext.BaseDirectory, "data"));

Measure("2,000 standing", (_, _, _) => []);
Measure("2,000 marching in groups of 50", (match, random, tick) =>
    tick % 200 != 0 ? [] : Enumerable.Range(0, 40).Select(g => Command.Move(g / 20,
        Enumerable.Range(g / 20 * PerPlayer + g % 20 * 50, 50), random.Next(512), random.Next(512))).ToList());
Measure("same, with the ground changing at every tick", (match, random, tick) =>
{
    var commands = tick % 200 != 0 ? new List<Command>() : Enumerable.Range(0, 40).Select(g => Command.Move(g / 20,
        Enumerable.Range(g / 20 * PerPlayer + g % 20 * 50, 50), random.Next(512), random.Next(512))).ToList();
    commands.Add(Command.Reshape(0, random.Next(512), random.Next(512), 8, random.Next(80) - 40));
    return commands;
});
Measure("40 groups marching, 3 rivers, constant dams and channels", (match, random, tick) =>
{
    var commands = tick % 200 != 0 ? new List<Command>() : Enumerable.Range(0, 40).Select(g => Command.Move(g / 20,
        Enumerable.Range(g / 20 * PerPlayer + g % 20 * 50, 50), random.Next(512), random.Next(512))).ToList();
    if (tick % 5 == 0) commands.Add(Command.Reshape(0, random.Next(512), random.Next(512), 8, random.Next(80) - 40));
    return commands;
}, springs: 3);
Measure("two villages of 1,000 people, 3 rivers", (match, random, tick) => tick != 0 ? [] :
    Enumerable.Range(0, 60).Select(i => Command.Build(i % 2, rules.Buildings[i % 3], (i % 2) * 256 + random.Next(60) - 30, (i % 2) * 256 + random.Next(60) - 30))
    .Concat(Enumerable.Range(0, 180).Select(i =>
    {
        // Nine in ten are sent to work, in groups of ten around their own village.
        int player = i % 2, home = match.World.Index(player * 256, player * 256);
        var near = match.Sources.All.Where(s => match.World.Spacing(home, s.Cell) < 60).ToList();
        int cell = near[random.Next(near.Count)].Cell;
        return Command.Work(player, Enumerable.Range(player * PerPlayer + i / 2 * 10, 10), match.World.XOf(cell), match.World.ZOf(cell));
    })).ToList(),
    springs: 3, villages: true);
Measure("20 single orders per second", (match, random, _) =>
    [Command.Move(random.Next(2), Enumerable.Range(0, PerPlayer * 2).Skip(random.Next(PerPlayer * 2)).Take(1), random.Next(512), random.Next(512))]);

void Measure(string name, Func<Match, DeterministicRandom, int, List<Command>> commands, int springs = 0, bool villages = false)
{
    var match = new Match(new MatchSetup(3, 9, PerPlayer, springs, villages), rules);
    var random = new DeterministicRandom(9);
    for (int i = 0; i < 100; i++) match.Step([]);
    var times = new List<double>();
    for (int tick = 0; tick < 1000; tick++)
    {
        var now = commands(match, random, tick);
        long start = Stopwatch.GetTimestamp();
        match.Step(now);
        times.Add(Stopwatch.GetElapsedTime(start).TotalMilliseconds);
    }
    long hash = Stopwatch.GetTimestamp();
    match.Checksum();
    double checksum = Stopwatch.GetElapsedTime(hash).TotalMilliseconds;
    int walking = Enumerable.Range(0, match.Units.Count).Count(u => !match.Units.IsIdle(u));
    times.Sort();
    Console.WriteLine($"{name}: average {times.Average():0.0} ms, 99% under {times[989]:0.0}, worst {times[^1]:0.0}; still walking {walking}; checksum {checksum:0.0} ms; active water {match.World.Water.ActiveCells}");
}
