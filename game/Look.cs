using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using Godot;
using Spiritseers.Simulation;
using Resource = Spiritseers.Simulation.Resource;

namespace Spiritseers.Game;

/// <summary>
/// How the game looks and is controlled, read from interface.json. It never changes a match:
/// whatever does belongs to <see cref="Rules"/>.
/// </summary>
public sealed class Look
{
    private static Look? _now;

    public static Look Now => _now ??= Load();

    /// <summary>Beside the game's folder while developing, beside the program once exported.</summary>
    public static string DataFolder { get; } = OS.HasFeature("template")
        ? Path.Combine(Path.GetDirectoryName(OS.GetExecutablePath())!, "data")
        : Path.GetFullPath(Path.Combine(ProjectSettings.GlobalizePath("res://"), "..", "data"));

    public required MatchLook Match { get; init; }
    public required CameraLook Camera { get; init; }
    public required LightLook Light { get; init; }
    public required PeopleLook People { get; init; }
    public required SceneryLook Scenery { get; init; }
    public required SourceLook[] Sources { get; init; }
    public required ResourceLook[] Resources { get; init; }
    public required BuildingLook[] Buildings { get; init; }
    public required ControlLook Controls { get; init; }
    public required KeyLook Keys { get; init; }
    public required HudLook Hud { get; init; }
    public required TextLook Texts { get; init; }

    public ResourceLook Of(Resource resource) => Resources.First(r => r.Resource == resource);

    private static Look Load()
    {
        var format = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
            AllowDuplicateProperties = false,
            RespectNullableAnnotations = true,
            ReadCommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true,
            Converters = { new ColorReader(), new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false) },
        };
        try
        {
            var look = JsonSerializer.Deserialize<Look>(File.ReadAllText(Path.Combine(DataFolder, "interface.json")), format)!;
            foreach (var resource in Enum.GetValues<Resource>())
                if (look.Resources.All(r => r.Resource != resource)) throw new InvalidDataException($"interface.json: resource {resource} is missing.");
            if (look.People.Tribes.Length == 0 || look.Scenery.Tribes.Length == 0) throw new InvalidDataException("interface.json: tribes need a colour.");
            return look;
        }
        catch (JsonException e)
        {
            throw new InvalidDataException($"interface.json: {e.Message}", e);
        }
    }

    /// <summary>Red, green and blue from 0 to 1, as a list of three numbers.</summary>
    private sealed class ColorReader : JsonConverter<Color>
    {
        public override Color Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options) =>
            JsonSerializer.Deserialize<float[]>(ref reader, options) is [var r, var g, var b] ? new Color(r, g, b) : throw new JsonException("A colour needs three numbers.");

        public override void Write(Utf8JsonWriter writer, Color color, JsonSerializerOptions options) => throw new NotSupportedException();
    }
}

public sealed class MatchLook
{
    public required int Seed { get; init; }

    /// <summary>After a hitch the match slows down instead of freezing the window while it catches up.</summary>
    public required int MostTicksPerFrame { get; init; }
    public required int FastSpeed { get; init; }
}

public sealed class CameraLook
{
    public required float NearDistance { get; init; }
    public required float FarGlobeRadii { get; init; }
    public required float FieldOfView { get; init; }
    public required float NearPlane { get; init; }
    public required float FarPlane { get; init; }
    public required float StartZoom { get; init; }
    public required float HomeZoom { get; init; }
    public required float DoubleClickZoom { get; init; }
    public required float SpringZoom { get; init; }
    public required float ZoomStep { get; init; }
    public required float Ease { get; init; }
    public required float MovePerDistance { get; init; }
    public required float FastestMove { get; init; }
    public required float LongestDrag { get; init; }
    public required float EdgePixels { get; init; }
    public required float KeyTurn { get; init; }
    public required float MouseTurn { get; init; }

    /// <summary>Tilt in degrees up close, at the middle zoom, and from orbit.</summary>
    public required float NearPitch { get; init; }
    public required float MiddlePitch { get; init; }
    public required float FarPitch { get; init; }
    public required float MiddleZoom { get; init; }

    /// <summary>The planet is this many times larger up close, so the ground looks flatter, until the globe zoom.</summary>
    public required float NearRadius { get; init; }
    public required float GlobeZoom { get; init; }
    public required float CentreFromZoom { get; init; }
    public required float Clearance { get; init; }
    public required float HomeOffset { get; init; }
    public required float SpaceFromZoom { get; init; }
    public required float SpaceToZoom { get; init; }
    public required Color Sky { get; init; }
    public required Color Space { get; init; }
    public required float ShadowPerDistance { get; init; }
    public required float NearestShadow { get; init; }
    public required float FarthestShadow { get; init; }
}

public sealed class LightLook
{
    public required Color Ambient { get; init; }
    public required float AmbientEnergy { get; init; }
    public required Color Sun { get; init; }
    public required float SunEnergy { get; init; }
    public required float SunPitch { get; init; }
    public required float SunYaw { get; init; }
}

public sealed class PeopleLook
{
    public required Color[] Tribes { get; init; }
    public required Color Selected { get; init; }
    public required float MiddleHeight { get; init; }

    /// <summary>Seen from orbit a person would be about one pixel, so beyond this distance they grow.</summary>
    public required float GrowFromDistance { get; init; }
    public required float TurnEase { get; init; }

    /// <summary>Smaller steps are shoves inside a standing crowd, and do not turn anyone.</summary>
    public required float SmallestTurnStep { get; init; }
    public required float ClickReach { get; init; }
    public required float SmallestClick { get; init; }
    public required float HiddenMargin { get; init; }
}

public sealed class SceneryLook
{
    public required Color[] Tribes { get; init; }
    public required int RefreshTicks { get; init; }
    public required Color Site { get; init; }
    public required float SiteBlend { get; init; }
    public required float SiteLowest { get; init; }
    public required float SiteWoodShare { get; init; }
    public required float DamageDarkens { get; init; }
    /// <summary>The selected flag, or the one of the selected house, and the buildings that chose it.</summary>
    public required Color Chosen { get; init; }
    public required float ChosenBlend { get; init; }

    /// <summary>Taller than the trees, or flags would hide among them.</summary>
    public required float FlagSize { get; init; }
    public required float HomeRing { get; init; }
    public required Color CanPlace { get; init; }
    public required Color CannotPlace { get; init; }
    public required float GhostGlow { get; init; }
    public required float SizeLeast { get; init; }
    public required float SizeSpread { get; init; }
}

public sealed class SourceLook
{
    public required string Source { get; init; }

    /// <summary>Size once used up, compared with a full one.</summary>
    public required float EmptySize { get; init; }
}

public sealed class ResourceLook
{
    public required Resource Resource { get; init; }
    public required string Name { get; init; }
    public required Color Color { get; init; }
    public required Color LoadColor { get; init; }
}

/// <summary>One button of the building menu, in the order of the file.</summary>
public sealed class BuildingLook
{
    public required string Building { get; init; }
    public required string Name { get; init; }
    public required string Description { get; init; }
    public required Key Key { get; init; }
}

public sealed class ControlLook
{
    /// <summary>Pixels the mouse may move during a click before it becomes a drag.</summary>
    public required float ClickSlack { get; init; }

    /// <summary>Pixels around the upper half of a flag where a click takes it.</summary>
    public required float FlagReach { get; init; }
    public required int BrushRadius { get; init; }
    public required int BrushStep { get; init; }
    public required int SmallestBrush { get; init; }
    public required int LargestBrush { get; init; }
    public required int BrushStrength { get; init; }
}

public sealed class KeyLook
{
    public required Key Forward { get; init; }
    public required Key Back { get; init; }
    public required Key Left { get; init; }
    public required Key Right { get; init; }
    public required Key TurnLeft { get; init; }
    public required Key TurnRight { get; init; }
    public required Key North { get; init; }
    public required Key Home { get; init; }
    public required Key EdgeScroll { get; init; }
    public required Key Fullscreen { get; init; }
    public required Key Help { get; init; }
    public required Key Idle { get; init; }
    public required Key Cancel { get; init; }
    public required Key Demolish { get; init; }
    public required Key Flag { get; init; }
    public required Key Brush { get; init; }
    public required Key Spring { get; init; }
    public required Key NextSpring { get; init; }
    public required Key Speed { get; init; }

    /// <summary>Writes the real keys in place of names in braces, such as {home}.</summary>
    public string Fill(string text)
    {
        foreach (var property in typeof(KeyLook).GetProperties())
            text = text.Replace($"{{{JsonNamingPolicy.CamelCase.ConvertName(property.Name)}}}", property.GetValue(this)!.ToString());
        return text;
    }
}

public sealed class HudLook
{
    public required Color Panel { get; init; }
    public required float PanelOpacity { get; init; }
    public required int Corner { get; init; }
    public required int PaddingSide { get; init; }
    public required int PaddingTop { get; init; }
    public required int Margin { get; init; }
    public required int Separation { get; init; }
    public required int Outline { get; init; }
    public required Color Alert { get; init; }
    public required Color Hint { get; init; }
    public required float QuietOpacity { get; init; }
    public required float Left { get; init; }
    public required float HelpHintTop { get; init; }
    public required float StatusTop { get; init; }
    public required float HelpTop { get; init; }
    public required Color Box { get; init; }
    public required float BoxOpacity { get; init; }
}

public sealed class TextLook
{
    public required string People { get; init; }
    public required string Idle { get; init; }
    public required string IdleTip { get; init; }
    public required string Stock { get; init; }
    public required string BuildButton { get; init; }
    public required string BuildCost { get; init; }
    public required string BuildPlaces { get; init; }
    public required string BuildFarmers { get; init; }
    public required string Demolish { get; init; }
    public required string DemolishTip { get; init; }
    public required string Flag { get; init; }
    public required string FlagTip { get; init; }
    public required string HelpHint { get; init; }
    public required string NoStore { get; init; }
    public required string SiteWaits { get; init; }
    public required string NoPlaces { get; init; }
    public required string NeedsFood { get; init; }
    public required string HintBrush { get; init; }
    public required string HintDemolish { get; init; }
    public required string HintPlace { get; init; }
    public required string HintDig { get; init; }
    public required string HintPlant { get; init; }
    public required string HintHouse { get; init; }
    public required string HintHouseSet { get; init; }
    public required string HintFlag { get; init; }
    public required string HintOnePerson { get; init; }
    public required string HintPeople { get; init; }
    public required string Status { get; init; }
    public required string[] Help { get; init; }
}
