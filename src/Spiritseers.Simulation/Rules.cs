using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Spiritseers.Simulation;

/// <summary>
/// Every value of the simulation, read from the files in the data folder. The code holds the logic only.
/// Nothing has a fallback here: a value missing from a file is an error.
/// </summary>
public sealed class Rules
{
    private static readonly JsonSerializerOptions Format = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        AllowDuplicateProperties = false,
        RespectNullableAnnotations = true,
        IgnoreReadOnlyProperties = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false) },
    };

    public required IReadOnlyList<BuildingType> Buildings { get; init; }
    public required IReadOnlyList<SourceType> Sources { get; init; }
    public required VillageRules Village { get; init; }
    public required MovementRules Movement { get; init; }
    public required WaterRules Water { get; init; }
    public required MapRules Map { get; init; }
    public required EngineRules Engine { get; init; }

    /// <summary>Digest of all values. Two computers must have the same one to play together.</summary>
    [JsonIgnore]
    public ulong Fingerprint { get; private set; }

    public BuildingType Building(string id) => Buildings.First(b => b.Id == id);
    public SourceType Source(string id) => Sources.First(s => s.Id == id);

    public static Rules Load(string folder)
    {
        var rules = new Rules
        {
            Buildings = Read<BuildingType[]>(folder, "buildings"),
            Sources = Read<SourceType[]>(folder, "sources"),
            Village = Read<VillageRules>(folder, "village"),
            Movement = Read<MovementRules>(folder, "movement"),
            Water = Read<WaterRules>(folder, "water"),
            Map = Read<MapRules>(folder, "map"),
            Engine = Read<EngineRules>(folder, "engine"),
        };
        rules.Check();
        for (int i = 0; i < rules.Buildings.Count; i++) rules.Buildings[i].Index = i;
        for (int i = 0; i < rules.Sources.Count; i++) rules.Sources[i].Index = i;
        // From the values, not the files: spaces and line endings may differ between computers.
        ulong hash = 0;
        foreach (byte b in JsonSerializer.SerializeToUtf8Bytes(rules, Format)) hash = DeterministicRandom.Mix(hash ^ b);
        rules.Fingerprint = hash;
        return rules;
    }

    private static T Read<T>(string folder, string name)
    {
        string path = Path.Combine(folder, name + ".json");
        try
        {
            return JsonSerializer.Deserialize<T>(File.ReadAllText(path), Format) ?? throw new InvalidDataException($"{name}.json is empty.");
        }
        catch (JsonException e)
        {
            throw new InvalidDataException($"{name}.json: {e.Message}", e);
        }
    }

    // ---- Limits: only what would break the simulation, not what would be unbalanced.

    private void Check()
    {
        Need(Buildings.Count is > 0 and <= byte.MaxValue, "buildings", "between 1 and 255 buildings are needed");
        Need(Buildings.Select(b => b.Id).Distinct().Count() == Buildings.Count, "buildings", "two buildings have the same id");
        foreach (var b in Buildings)
        {
            string at = $"buildings, {b.Id}";
            In(at, b.HalfSize, 0, 8);
            In(at, b.Health, 1, 1_000_000);
            In(at, b.Wood, 0, 10_000);
            In(at, b.BuildSeconds, 1, 100_000);
            In(at, b.Places, 0, 10_000);
            In(at, b.BirthFood, 0, 10_000);
            In(at, b.BirthSeconds, 0, 100_000);
            In(at, b.Farmers, 0, 100);
            In(at, b.HarvestSeconds, b.Farmers > 0 ? 1 : 0, 100_000);
            if (b.Digs is { } digs)
            {
                In(at, digs.SlopeDecimetres, 1, Movement.SteepestClimbDecimetres);
                In(at, digs.HalfWidth, 0, 8);
                In(at, digs.MostRows, 1, 1000);
                In(at, digs.AimCells, 1, 30);
                Need(b.Walkable && b.HalfSize == 0 && b.Places == 0 && b.BirthSeconds == 0 && b.Farmers == 0 && b.Stores.Count == 0, at, "something that digs must be walkable, with halfSize 0, and do nothing else");
            }
            Need(b.BirthFood > 0 == b.BirthSeconds > 0, at, "birthFood and birthSeconds go together");
            Need(b.Farmers == 0 || (b.Walkable && b.HalfSize > 0 && b.BirthSeconds == 0), at, "farmers need a walkable building larger than one cell, without births");
        }
        // Without any depot nothing can be gathered, so one that takes everything must be free to start again.
        Need(Buildings.Any(b => b.FirstIsFree && Enum.GetValues<Resource>().All(b.Stores.Contains)), "buildings", "one building that stores everything must have firstIsFree");

        Need(Sources.Count is > 0 and <= byte.MaxValue, "sources", "between 1 and 255 sources are needed");
        Need(Sources.Select(s => s.Id).Distinct().Count() == Sources.Count, "sources", "two sources have the same id");
        foreach (var s in Sources)
        {
            string at = $"sources, {s.Id}";
            In(at, s.Amount, Village.LoadSize, 1_000_000);
            In(at, s.Gatherers, 1, 100);
            In(at, s.GatherSeconds, 1, 100_000);
            In(at, s.GrowSeconds, 1, 100_000);
        }

        In("village", Village.StartPeople, 1, 1000);
        In("village", Village.StartPeopleDistance, 0, 50);
        In("village", Village.StartFood, 0, 1_000_000);
        In("village", Village.StartWood, 0, 1_000_000);
        In("village", Village.StartStone, 0, 1_000_000);
        Need(Buildings.Any(b => b.Id == Village.StartBuilding), "village", $"startBuilding \"{Village.StartBuilding}\" is not in buildings.json");
        In("village", Village.LoadSize, 1, 200);
        In("village", Village.BuildersPerSite, 1, 60);
        In("village", Village.SearchRange, 1, 1000);
        In("village", Village.CallRange, 1, 1000);
        In("village", Village.CallEverySeconds, 1, 1000);
        In("village", Village.RestSeconds, 0, 1000);
        In("village", Village.WaitSeconds, 1, 1000);
        In("village", Village.RetrySeconds, 1, 1000);
        In("village", Village.AvoidSeconds, 1, 1000);
        In("village", Village.DemolishReturnPercent, 0, 100);
        In("village", Village.MostUnevenDecimetres, 0, 1000);
        In("village", Village.GroundToleratedDecimetres, 0, 1000);
        In("village", Village.GroundCollapseDecimetres, Village.GroundToleratedDecimetres, 1000);
        In("village", Village.GroundDamagePerSecond, 0, 1_000_000);

        // Faster than a cell per tick, people could jump over a wall.
        In("movement", Movement.WalkMillimetresPerSecond, 100, 15_000);
        // Slower uphill than this, a climb would cost more than the route search can count.
        In("movement", Movement.UphillSpeedPercent, 46, 100);
        In("movement", Movement.EscapeSpeedPercent, 1, 100);
        In("movement", Movement.SteepestClimbDecimetres, 1, 1000);
        In("movement", Movement.GentleClimbDecimetres, 0, Movement.SteepestClimbDecimetres);
        In("movement", Movement.BodyMillimetres, 100, 1000);
        In("movement", Movement.ElbowRoomMillimetres, 0, 1000);
        Need(Movement.BodyMillimetres + Movement.ElbowRoomMillimetres <= 1000, "movement", "bodyMillimetres plus elbowRoomMillimetres must stay within 1000, the size of a cell");
        In("movement", Movement.PushDivisor, 1, 1000);
        In("movement", Movement.ArriveMillimetres, 1, 1000);
        In("movement", Movement.CrowdPercent, 1, 1000);
        In("movement", Movement.WalkPatience, 1, 100);
        In("movement", Movement.WalkGraceSeconds, 0, 1000);
        In("movement", Movement.RetrySeconds, 1, 1000);

        In("water", Water.SpringLitresPerSecond, 100, 100_000);
        In("water", Water.DeepFromMillimetres, 1, 100_000);
        In("water", Water.FordBelowMillimetres, 0, Water.DeepFromMillimetres - 1);
        In("water", Water.FilmMillimetres, 0, 10_000);
        In("water", Water.SoakSecondsPerMillimetre, 1, 1000);
        // Beyond these the waves grow by themselves instead of calming down.
        In("water", Water.FlowKeptPermille, 1, 999);
        In("water", Water.PushDivisor, 40_000, 10_000_000);
        In("water", Water.FastestDivisor, 3, 100);
        In("water", Water.ShallowMillimetres, 1, 100_000);
        In("water", Water.BedSoftnessMillimetres, 0, 10_000);
        In("water", Water.PushDepthMillimetres, 0, 400);
        In("water", Water.StillMillimetres, 0, 100);

        In("map", Map.SizeLog2, World.SmallestLog2, World.LargestLog2);
        In("map", Map.Springs, 0, 100);
        In("map", Map.SpringSpacingPercent, 0, 100);
        In("map", Map.RiverSeconds, 0, 1000);
        In("map", Map.LowestDecimetres, -10_000, -1);
        In("map", Map.HighestDecimetres, 1, 10_000);
        In("map", Map.Octaves, 1, 10);
        In("map", Map.FeaturesAcross, 1, 16);
        Need((Map.FeaturesAcross & (Map.FeaturesAcross - 1)) == 0, "map", "featuresAcross must be 1, 2, 4, 8 or 16");
        In("map", Map.SeaNoise, 0, 1023);
        In("map", Map.HeightPercent, 1, 1000);
        In("map", Map.MountainsFromDecimetres, 0, 10_000);
        In("map", Map.MountainSteepnessPercent, 0, 1000);
        In("map", Map.SummitsFromDecimetres, 0, 10_000);
        In("map", Map.SummitsRoomDecimetres, 0, 10_000);
        In("map", Map.SummitsSoftnessDecimetres, 1, 10_000);
        In("map", Map.StartHeightDecimetres, 1, Map.HighestDecimetres);
        In("map", Map.StartFlatPermille, 0, 500);
        In("map", Map.StartBlendPermille, Map.StartFlatPermille + 40, 1000);
        In("map", Map.SourcesClearOfStart, 0, 1000);
        In("map", Map.SourcesFromDecimetres, 0, 10_000);
        In("map", Map.SourcesToDecimetres, Map.SourcesFromDecimetres, 10_000);
        In("map", Map.SourcesSteepestDecimetres, 0, 1000);
        foreach (var c in Map.StartSources)
        {
            Known(c.Source);
            In("map, startSources", c.Radius, 0, 50);
            In("map, startSources", c.Spacing, 1, 50);
        }
        foreach (var p in Map.Patches)
        {
            Known(p.Source);
            In("map, patches", p.NoiseAbove, 0, 1023);
            In("map, patches", p.Per1024, 0, 1024);
        }
        foreach (var s in Map.Scattered)
        {
            Known(s.Source);
            In("map, scattered", s.Per1024, 0, 1024);
        }

        In("engine", Engine.GroupRoutesPerTick, 1, 1000);
        In("engine", Engine.WorkerRoutesPerTick, 1, 1000);
        In("engine", Engine.WorkerRouteCells, 1, 1_000_000);
        In("engine", Engine.LookAheadCells, 1, 50);
        In("engine", Engine.EscapeRangeCells, 1, 100);

        void Known(string id) => Need(Sources.Any(s => s.Id == id), "map", $"source \"{id}\" is not in sources.json");
    }

    private static void In(string where, int value, int least, int most, [CallerArgumentExpression(nameof(value))] string field = "")
    {
        string name = JsonNamingPolicy.CamelCase.ConvertName(field[(field.LastIndexOf('.') + 1)..]);
        Need(value >= least && value <= most, where, $"{name} is {value}, but must be between {least} and {most}");
    }

    private static void Need(bool fine, string where, string problem)
    {
        if (!fine) throw new InvalidDataException($"{where}: {problem}.");
    }
}

/// <summary>What a building costs and does. The code only looks at these values, never at the id.</summary>
public sealed class BuildingType
{
    [JsonIgnore] public int Index { get; internal set; }
    public required string Id { get; init; }

    /// <summary>Cells on each side of the middle one.</summary>
    public required int HalfSize { get; init; }
    public required bool Walkable { get; init; }
    public required int Health { get; init; }
    public required int Wood { get; init; }
    public required int BuildSeconds { get; init; }

    /// <summary>Costs nothing to whoever owns none.</summary>
    public required bool FirstIsFree { get; init; }

    /// <summary>How many people it adds to the size of the village.</summary>
    public required int Places { get; init; }
    public required int BirthFood { get; init; }
    public required int BirthSeconds { get; init; }
    public required IReadOnlyList<Resource> Stores { get; init; }
    public required int Farmers { get; init; }
    public required int HarvestSeconds { get; init; }

    /// <summary>What it digs, for something that changes the ground and then is gone. Most buildings have none.</summary>
    public DigRules? Digs { get; init; }

    public bool RaisesChildren => BirthSeconds > 0;

    /// <summary>People come out of it, so it can choose a flag.</summary>
    public bool SendsPeople => RaisesChildren;
    public bool IsFarmed => Farmers > 0;
    internal int BuildTicks => BuildSeconds * Match.TicksPerSecond;
    internal int BirthTicks => BirthSeconds * Match.TicksPerSecond;
    internal int HarvestTicks => HarvestSeconds * Match.TicksPerSecond;
}

/// <summary>A way cut into a slope.</summary>
public sealed class DigRules
{
    /// <summary>How much the way climbs at every cell.</summary>
    public required int SlopeDecimetres { get; init; }

    /// <summary>Cells on each side of the middle one.</summary>
    public required int HalfWidth { get; init; }

    /// <summary>Longest way that can be dug.</summary>
    public required int MostRows { get; init; }

    /// <summary>Cells around the click where the slope is looked for.</summary>
    public required int AimCells { get; init; }
}

/// <summary>Something to gather.</summary>
public sealed class SourceType
{
    [JsonIgnore] public int Index { get; internal set; }
    public required string Id { get; init; }
    public required Resource Gives { get; init; }
    public required int Amount { get; init; }
    public required int Gatherers { get; init; }

    /// <summary>For one unit.</summary>
    public required int GatherSeconds { get; init; }

    /// <summary>For one unit to grow back.</summary>
    public required int GrowSeconds { get; init; }

    internal int GatherTicks => GatherSeconds * Match.TicksPerSecond;
    internal int GrowTicks => GrowSeconds * Match.TicksPerSecond;
}

public sealed class VillageRules
{
    public required int StartPeople { get; init; }
    public required int StartPeopleDistance { get; init; }
    public required int StartFood { get; init; }
    public required int StartWood { get; init; }
    public required int StartStone { get; init; }
    public required string StartBuilding { get; init; }

    /// <summary>How much one person carries in a trip.</summary>
    public required int LoadSize { get; init; }
    public required int BuildersPerSite { get; init; }

    /// <summary>Cells around the place pointed at where more of the same work is looked for.</summary>
    public required int SearchRange { get; init; }

    /// <summary>Cells from which sites and houses call free people.</summary>
    public required int CallRange { get; init; }
    public required int CallEverySeconds { get; init; }

    /// <summary>How long someone the player moved is left alone.</summary>
    public required int RestSeconds { get; init; }

    /// <summary>Pause when others are already on it.</summary>
    public required int WaitSeconds { get; init; }

    /// <summary>Pause when there is nothing to work with.</summary>
    public required int RetrySeconds { get; init; }

    /// <summary>How long a place nobody could reach is left alone.</summary>
    public required int AvoidSeconds { get; init; }
    public required int DemolishReturnPercent { get; init; }

    /// <summary>Largest height difference under a new building. The builders level the rest.</summary>
    public required int MostUnevenDecimetres { get; init; }

    /// <summary>Ground moving more than this damages a building; more than the next one brings it down.</summary>
    public required int GroundToleratedDecimetres { get; init; }
    public required int GroundCollapseDecimetres { get; init; }
    public required int GroundDamagePerSecond { get; init; }

    internal int CallTicks => CallEverySeconds * Match.TicksPerSecond;
    internal int RestTicks => RestSeconds * Match.TicksPerSecond;
    internal int WaitTicks => WaitSeconds * Match.TicksPerSecond;
    internal int RetryTicks => RetrySeconds * Match.TicksPerSecond;
    internal int AvoidTicks => AvoidSeconds * Match.TicksPerSecond;
}

public sealed class MovementRules
{
    public required int WalkMillimetresPerSecond { get; init; }
    public required int UphillSpeedPercent { get; init; }

    /// <summary>Speed out of deep water, or from under a new building.</summary>
    public required int EscapeSpeedPercent { get; init; }

    /// <summary>Largest climb per cell that does not slow down, and largest that can be walked at all.</summary>
    public required int GentleClimbDecimetres { get; init; }
    public required int SteepestClimbDecimetres { get; init; }

    public required int BodyMillimetres { get; init; }

    /// <summary>Beyond the body: close enough to somebody who has arrived to stop as well.</summary>
    public required int ElbowRoomMillimetres { get; init; }

    /// <summary>Higher means softer pushes in a crowd.</summary>
    public required int PushDivisor { get; init; }
    public required int ArriveMillimetres { get; init; }

    /// <summary>Size of the crowd that forms at the goal, compared with the square root of the people in it.</summary>
    public required int CrowdPercent { get; init; }

    /// <summary>A walk is given up after this many times what it should take, plus some seconds.</summary>
    public required int WalkPatience { get; init; }
    public required int WalkGraceSeconds { get; init; }
    public required int RetrySeconds { get; init; }

    internal int Speed => Fixed.FromMillimetres(WalkMillimetresPerSecond, Match.TicksPerSecond);
    internal int Body => Fixed.FromMillimetres(BodyMillimetres);
    internal int ElbowRoom => Fixed.FromMillimetres(ElbowRoomMillimetres);
    internal int Arrive => Fixed.FromMillimetres(ArriveMillimetres);
    internal int WalkGraceTicks => WalkGraceSeconds * Match.TicksPerSecond;
    internal int RetryTicks => RetrySeconds * Match.TicksPerSecond;
}

public sealed class WaterRules
{
    public required int SpringLitresPerSecond { get; init; }

    /// <summary>Two thresholds, so ripples around one value do not open and close a ford at every tick.</summary>
    public required int DeepFromMillimetres { get; init; }
    public required int FordBelowMillimetres { get; init; }

    /// <summary>Thinner water is a film: it soaks away unless a pool feeds it.</summary>
    public required int FilmMillimetres { get; init; }

    /// <summary>Any faster and a mountain drinks its own river.</summary>
    public required int SoakSecondsPerMillimetre { get; init; }

    /// <summary>Share of its speed that water keeps at each tick.</summary>
    public required int FlowKeptPermille { get; init; }

    /// <summary>Below this depth the bed slows water down, which keeps a river together instead of a wide sheet.</summary>
    public required int ShallowMillimetres { get; init; }
    public required int BedSoftnessMillimetres { get; init; }

    /// <summary>The push on water grows with its depth plus this, and shrinks with the divisor.</summary>
    public required int PushDepthMillimetres { get; init; }
    public required int PushDivisor { get; init; }

    /// <summary>At most this fraction of the depth moves in one tick.</summary>
    public required int FastestDivisor { get; init; }

    /// <summary>Smaller differences in level do not move water.</summary>
    public required int StillMillimetres { get; init; }

    /// <summary>Millimetres per tick on each of a spring's five cells. A litre is a millimetre on one square metre.</summary>
    internal int SpringFlow => SpringLitresPerSecond / Match.TicksPerSecond / Water.SpringCells;
    internal int SoakTicks => SoakSecondsPerMillimetre * Match.TicksPerSecond;
}

public sealed class MapRules
{
    /// <summary>Cells along a side, as a power of two.</summary>
    public required int SizeLog2 { get; init; }
    public required int Springs { get; init; }
    public required int SpringSpacingPercent { get; init; }

    /// <summary>How long rivers run before the match starts.</summary>
    public required int RiverSeconds { get; init; }

    public required int LowestDecimetres { get; init; }
    public required int HighestDecimetres { get; init; }

    /// <summary>Layers of noise, each with details half as large as the one before.</summary>
    public required int Octaves { get; init; }
    public required int FeaturesAcross { get; init; }

    /// <summary>Noise, from 0 to 1023, that ends up at sea level: higher means more sea.</summary>
    public required int SeaNoise { get; init; }
    public required int HeightPercent { get; init; }

    /// <summary>Above this height the slopes get steeper, so mountains are real barriers.</summary>
    public required int MountainsFromDecimetres { get; init; }
    public required int MountainSteepnessPercent { get; init; }

    /// <summary>Above this height summits are rounded off within the given room, instead of being cut flat.</summary>
    public required int SummitsFromDecimetres { get; init; }
    public required int SummitsRoomDecimetres { get; init; }
    public required int SummitsSoftnessDecimetres { get; init; }

    public required int StartHeightDecimetres { get; init; }

    /// <summary>Share of the map's side that is level around a start, and where the land is wild again.</summary>
    public required int StartFlatPermille { get; init; }
    public required int StartBlendPermille { get; init; }
    public required IReadOnlyList<Cluster> StartSources { get; init; }

    public required int SourcesClearOfStart { get; init; }
    public required int SourcesFromDecimetres { get; init; }
    public required int SourcesToDecimetres { get; init; }
    public required int SourcesSteepestDecimetres { get; init; }

    /// <summary>Sources that grow close together, such as woods.</summary>
    public required IReadOnlyList<Patch> Patches { get; init; }

    /// <summary>Sources found one by one anywhere.</summary>
    public required IReadOnlyList<Stray> Scattered { get; init; }

    internal int RiverTicks => RiverSeconds * Match.TicksPerSecond;

    public sealed class Cluster
    {
        public required string Source { get; init; }
        public required int X { get; init; }
        public required int Z { get; init; }
        public required int Radius { get; init; }
        public required int Spacing { get; init; }
    }

    public sealed class Patch
    {
        public required string Source { get; init; }
        public required int NoiseAbove { get; init; }
        public required int Per1024 { get; init; }
    }

    public sealed class Stray
    {
        public required string Source { get; init; }
        public required int Per1024 { get; init; }
    }
}

/// <summary>How much work a tick may do. More makes people react sooner and the computer work harder.</summary>
public sealed class EngineRules
{
    public required int GroupRoutesPerTick { get; init; }
    public required int WorkerRoutesPerTick { get; init; }

    /// <summary>Enough to go around a hill, not to search a continent for a tree on another island.</summary>
    public required int WorkerRouteCells { get; init; }
    public required int LookAheadCells { get; init; }
    public required int EscapeRangeCells { get; init; }
}
