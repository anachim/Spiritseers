using System.Diagnostics;
using Spiritseers.Simulation;

// Milliseconds per tick on a full-size world. A tick must stay well under 50 ms, and share it with drawing.
const int PerPlayer = 1000;

Measure("2.000 fermi", (_, _, _) => []);
Measure("2.000 in marcia, gruppi da 50", (match, random, tick) =>
    tick % 200 != 0 ? [] : Enumerable.Range(0, 40).Select(g => Command.Move(g / 20,
        Enumerable.Range(g / 20 * PerPlayer + g % 20 * 50, 50), random.Next(512), random.Next(512))).ToList());
Measure("come sopra, terreno modificato a ogni tick", (match, random, tick) =>
{
    var commands = tick % 200 != 0 ? new List<Command>() : Enumerable.Range(0, 40).Select(g => Command.Move(g / 20,
        Enumerable.Range(g / 20 * PerPlayer + g % 20 * 50, 50), random.Next(512), random.Next(512))).ToList();
    commands.Add(Command.Reshape(0, random.Next(512), random.Next(512), 8, random.Next(80) - 40));
    return commands;
});
Measure("40 gruppi in marcia, 3 fiumi, dighe e canali di continuo", (match, random, tick) =>
{
    var commands = tick % 200 != 0 ? new List<Command>() : Enumerable.Range(0, 40).Select(g => Command.Move(g / 20,
        Enumerable.Range(g / 20 * PerPlayer + g % 20 * 50, 50), random.Next(512), random.Next(512))).ToList();
    if (tick % 5 == 0) commands.Add(Command.Reshape(0, random.Next(512), random.Next(512), 8, random.Next(80) - 40));
    return commands;
}, springs: 3);
Measure("20 ordini singoli al secondo", (match, random, _) =>
    [Command.Move(random.Next(2), Enumerable.Range(0, PerPlayer * 2).Skip(random.Next(PerPlayer * 2)).Take(1), random.Next(512), random.Next(512))]);

static void Measure(string name, Func<Match, DeterministicRandom, int, List<Command>> commands, int springs = 0)
{
    var match = new Match(new MatchSetup(3, 9, PerPlayer, springs));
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
    Console.WriteLine($"{name}: media {times.Average():0.0} ms, 99% sotto {times[989]:0.0}, peggiore {times[^1]:0.0}; in cammino alla fine {walking}; checksum {checksum:0.0} ms; acqua attiva {match.World.Water.ActiveCells}");
}
