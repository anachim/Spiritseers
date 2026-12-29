using System.Text.RegularExpressions;

namespace Spiritseers.Simulation.Tests;

public class RulesTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("rules").FullName;

    public RulesTests()
    {
        foreach (string file in Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, "data"))) File.Copy(file, Path.Combine(_folder, Path.GetFileName(file)));
    }

    public void Dispose() => Directory.Delete(_folder, true);

    private Rules With(string file, string old, string now)
    {
        string path = Path.Combine(_folder, file), text = File.ReadAllText(path);
        Assert.Contains(old, text);
        File.WriteAllText(path, text.Replace(old, now));
        return Rules.Load(_folder);
    }

    [Fact]
    public void The_files_of_the_game_are_valid_and_playable()
    {
        var rules = Rules.Load(Path.Combine(AppContext.BaseDirectory, "live-data"));
        var match = new Match(new MatchSetup(1, rules.Map.SizeLog2, rules.Village.StartPeople, rules.Map.Springs, true), rules);
        match.Run(200);
        Assert.Equal(rules.Village.StartPeople, match.Villages[0].People);
    }

    [Theory]
    [InlineData("buildings.json", "\"wood\": 4", "\"wood\": -4", "wood")]
    [InlineData("buildings.json", "\"birthFood\": 1", "\"birthFood\": 0", "birthFood")]
    [InlineData("buildings.json", "\"firstIsFree\": true", "\"firstIsFree\": false", "firstIsFree")]
    [InlineData("buildings.json", "\"id\": \"house\"", "\"id\": \"depot\"", "same id")]
    [InlineData("buildings.json", "[\"wood\"]", "[\"gold\"]", "stores")]
    [InlineData("sources.json", "\"amount\": 40,", "", "amount")]
    [InlineData("village.json", "\"startFood\"", "\"startFod\"", "startFod")]
    [InlineData("village.json", "\"loadSize\": 1,", "\"loadSize\": 1, \"loadSize\": 2,", "loadSize")]
    [InlineData("village.json", "\"startBuilding\": \"depot\"", "\"startBuilding\": \"castle\"", "castle")]
    [InlineData("movement.json", "\"bodyMillimetres\": 801", "\"bodyMillimetres\": 0.5", "bodyMillimetres")]
    [InlineData("movement.json", "\"uphillSpeedPercent\": 50", "\"uphillSpeedPercent\": 10", "uphillSpeedPercent")]
    [InlineData("water.json", "\"fordBelowMillimetres\": 350", "\"fordBelowMillimetres\": 500", "fordBelowMillimetres")]
    [InlineData("map.json", "\"source\": \"rock\"", "\"source\": \"gold\"", "gold")]
    [InlineData("engine.json", "{", "", "engine.json")]
    public void A_mistake_is_reported_with_its_file_and_field(string file, string old, string now, string named)
    {
        var problem = Assert.Throws<InvalidDataException>(() => With(file, old, now));
        Assert.Contains(Path.GetFileNameWithoutExtension(file), problem.Message);
        Assert.Contains(named, problem.Message);
    }

    [Fact]
    public void A_new_building_needs_no_code()
    {
        var rules = With("buildings.json", "\n]", """
            ,
              {
                "id": "longhouse",
                "halfSize": 2, "walkable": false, "health": 900,
                "wood": 3, "buildSeconds": 10, "firstIsFree": false,
                "places": 20, "birthFood": 2, "birthSeconds": 5,
                "stores": ["food"],
                "farmers": 0, "harvestSeconds": 0
              }
            ]
            """);
        var match = new Match(new MatchSetup(1, 9, 5, 0, true), rules);
        var type = rules.Building("longhouse");
        int spot = match.World.Square(0, 20).First(c => match.World.Spacing(0, c) > 5 && match.Buildings.CanPlace(type, c));
        match.Step([Command.Build(0, type, match.World.XOf(spot), match.World.ZOf(spot))]);
        match.Run(4000);
        var longhouse = match.Buildings.At(spot)!;
        Assert.True(longhouse.Done);
        Assert.Equal(900, longhouse.Health);
        Assert.Equal(25, match.Villages[0].Places);
        // Two food for each child, brought one at a time.
        Assert.Equal(5 + rules.Village.StartFood / 2, match.Villages[0].People);
        Assert.Equal(0, match.Villages[0].Stock(Resource.Food));
    }

    [Fact]
    public void Only_a_different_value_changes_the_fingerprint()
    {
        Assert.Equal(Make.Rules.Fingerprint, Rules.Load(_folder).Fingerprint);
        Assert.Equal(Make.Rules.Fingerprint, With("village.json", "\n", "\r\n  ").Fingerprint);
        Assert.NotEqual(Make.Rules.Fingerprint, With("village.json", "\"startFood\": 6", "\"startFood\": 7").Fingerprint);
    }

    [Fact]
    public void A_replay_recorded_with_other_values_is_refused()
    {
        var file = new MemoryStream();
        new Replay(new MatchSetup(1, 7, 5), Make.Rules).Save(file);
        file.Position = 0;
        var other = With("village.json", "\"startFood\": 6", "\"startFood\": 7");
        Assert.Contains("different data files", Assert.Throws<InvalidDataException>(() => Replay.Load(file, other)).Message);
    }

    /// <summary>Definitions, not choices. A new name here needs a very good reason: values belong to the data files.</summary>
    private static readonly HashSet<string> Definitions =
    [
        "Shift", "One", "TicksPerSecond", "TickSeconds", "ChunkShift", "ChunkSize", "SmallestLog2", "LargestLog2", "StraightCost", "DiagonalCost",
        "LabelBits", "Buckets", "Unknown", "Fine", "MillimetresPerHeight", "SpringCells", "Magic", "Version", "ChecksumInterval", "MaxUnits",
    ];

    [Fact]
    public void No_values_hide_in_the_code() => CheckCode();

    // The path of this file is known when compiling, wherever the tests run.
    private static void CheckCode([System.Runtime.CompilerServices.CallerFilePath] string here = "")
    {
        string root = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(here)!, "..", ".."));
        var files = new[] { "src", "game" }.SelectMany(d => Directory.GetFiles(Path.Combine(root, d), "*.cs", SearchOption.AllDirectories))
            .Where(f => !f.Split(Path.DirectorySeparatorChar).Any(part => part is "obj" or "bin" or ".godot")).ToList();
        Assert.True(files.Count > 20);
        var constant = new Regex(@"\b(?:const|static readonly)\s+(?:u?int|u?long|float|double|string|Color|Vector[23])\b(?:\[\])?\s+(.*)");
        foreach (string file in files)
        {
            // Stand-ins for the real models, and the script that drives the game by itself.
            if (Path.GetFileName(file) is "PlaceholderMesh.cs" or "SelfTest.cs") continue;
            string text = File.ReadAllText(file);
            foreach (System.Text.RegularExpressions.Match found in constant.Matches(text))
                foreach (System.Text.RegularExpressions.Match name in Regex.Matches(found.Groups[1].Value, @"(\w+)\s*="))
                    Assert.True(Definitions.Contains(name.Groups[1].Value), $"{Path.GetFileName(file)}: move {name.Groups[1].Value} to the data files.");
            Assert.False(Regex.IsMatch(text, @"new Color\(\s*[\d.]"), $"{Path.GetFileName(file)}: colours belong to interface.json.");
        }
    }
}
