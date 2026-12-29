using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

namespace Spiritseers.Simulation.Tests;

public class DeterminismTests
{
    private static ulong[] Play(ulong seed, int ticks, Replay? recording = null)
    {
        var match = new Match(new MatchSetup(seed, 7, 40), Make.Rules);
        recording ??= new Replay(match.Setup, Make.Rules);
        var random = new DeterministicRandom(seed);
        var sums = new ulong[ticks];
        for (int i = 0; i < ticks; i++)
        {
            recording.Step(match, Make.RandomCommands(random, match));
            sums[i] = match.Checksum();
        }
        return sums;
    }

    private static Replay Record(ulong seed, int ticks)
    {
        var replay = new Replay(new MatchSetup(seed, 7, 40), Make.Rules);
        Play(seed, ticks, replay);
        return replay;
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void Same_seed_and_commands_give_the_same_checksum_every_tick(ulong seed) =>
        Assert.Equal(Play(seed, 1000), Play(seed, 1000));

    [Fact]
    public void Different_seeds_give_different_matches() =>
        Assert.NotEqual(Play(1, 1)[0], Play(2, 1)[0]);

    /// <summary>
    /// Fixed value: it must be the same on every computer and build.
    /// Changing the rules changes it on purpose, and then it is updated here.
    /// </summary>
    [Fact]
    public void The_result_is_the_same_on_every_computer() =>
        Assert.Equal(4538860233957176789UL, Play(7, 1000)[^1]);

    [Fact]
    public void The_checksum_notices_every_kind_of_change()
    {
        ulong Sum(Action<Match> change)
        {
            var match = new Match(new MatchSetup(1, 7, 5), Make.Rules);
            match.Step([Command.Move(0, [0, 1], 30, 30)]);
            change(match);
            return match.Checksum();
        }
        ulong[] sums =
        [
            Sum(_ => { }),
            Sum(m => m.World.SetHeight(0, m.World.Height(0) + 1)),
            Sum(m => m.Units.Positions[0] = new Point(m.Units.Position(0).X + 1, m.Units.Position(0).Z)),
            Sum(m => m.Units.Owners[0] = 1),
            Sum(m => m.Units.Orders[0] = -1),
            Sum(m => m.Units.Finished[0] = 5),
            Sum(m => m.Random.Next()),
            Sum(m => m.Movement.Orders.Values.First().Reconsider = true),
            Sum(m => m.World.Water.AddSpring(5)),
            Sum(m => m.World.Water.Step()),
            Sum(m => m.Step([])),
        ];
        Assert.Equal(sums.Length, sums.Distinct().Count());
    }

    [Fact]
    public void The_checksum_notices_every_change_in_a_village()
    {
        ulong Sum(Action<Match> change)
        {
            var match = new Match(new MatchSetup(1, 7, 5, 0, true), Make.Rules);
            match.Step([Command.Work(0, [0], match.World.XOf(match.Sources.All[0].Cell), match.World.ZOf(match.Sources.All[0].Cell))]);
            match.Run(20);
            change(match);
            return match.Checksum();
        }
        ulong[] sums =
        [
            Sum(_ => { }),
            Sum(m => m.Sources.All[0].Amount--),
            Sum(m => m.Sources.All[0].AvoidUntil = 9),
            Sum(m => m.Buildings.All[0].Work--),
            Sum(m => m.Buildings.All[0].Wood--),
            Sum(m => m.Buildings.All[0].Health--),
            Sum(m => m.Buildings.All[0].Birth++),
            Sum(m => m.Buildings.All[0].Food++),
            Sum(m => m.Buildings.All[0].Gone = true),
            Sum(m => m.Villages[1].Add(Resource.Stone, 1)),
            Sum(m => m.Flags.Plant(3, 0)),
            Sum(m => m.Flags.Plant(3, 1)),
            Sum(m => m.Buildings.All[0].Flag = m.Flags.Plant(3, 0)),
            Sum(m => m.Workers[0].Job = Job.Stone),
            Sum(m => m.Workers[0].Load++),
            Sum(m => m.Workers[0].Timer++),
            Sum(m => m.Workers[0].Spot = 7),
            Sum(m => m.Workers[0].RestUntil++),
            Sum(m => m.Movement.Halt(0)),
        ];
        Assert.Equal(sums.Length, sums.Distinct().Count());
    }

    [Fact]
    public void A_saved_match_can_be_watched_again()
    {
        var replay = Record(4, 700);
        using var file = new MemoryStream();
        replay.Save(file);
        file.Position = 0;
        var loaded = Replay.Load(file, Make.Rules);
        int watched = 0;
        var end = loaded.Play(_ => watched++);
        Assert.Equal(700, watched);
        Assert.NotEmpty(loaded.Commands);
        Assert.Equal(replay.Play().Checksum(), end.Checksum());
    }

    [Fact]
    public void A_playback_that_differs_is_reported()
    {
        var replay = Record(4, 200);
        using var file = new MemoryStream();
        replay.Save(file);
        byte[] bytes = file.ToArray();
        bytes[8] ^= 1; // the seed
        Assert.Throws<InvalidDataException>(() => Replay.Load(new MemoryStream(bytes), Make.Rules).Play());
    }

    [Fact]
    public void Other_files_are_refused() =>
        Assert.Throws<InvalidDataException>(() => Replay.Load(new MemoryStream(new byte[64]), Make.Rules));

    /// <summary>These can differ between computers, so the rules may not use them.</summary>
    [Fact]
    public void The_simulation_avoids_everything_that_varies_between_computers()
    {
        var banned = new Regex(@"\b(float|double|decimal|MathF|DateTime|Stopwatch|Environment|Guid|GetHashCode|Parallel|Task|Thread|new Random)\b");
        string folder = Path.Combine(Path.GetDirectoryName(ThisFile())!, "../../src/Spiritseers.Simulation");
        var files = Directory.GetFiles(folder, "*.cs");
        Assert.NotEmpty(files);
        foreach (string file in files)
        {
            int number = 0;
            foreach (string line in File.ReadLines(file))
            {
                number++;
                Assert.False(banned.IsMatch(line.Split("//")[0]), $"{Path.GetFileName(file)}:{number}: {line.Trim()}");
            }
        }
    }

    private static string ThisFile([CallerFilePath] string path = "") => path;
}
