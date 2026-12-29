using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Spiritseers.Simulation;

namespace Spiritseers.Game;

/// <summary>Draws what stands on the ground: trees, berries, rocks and buildings.</summary>
public partial class SceneryView : Node3D
{
    private readonly SceneryLook _look = Look.Now.Scenery;

    private Match _match = null!;
    private PlanetView _planet = null!;
    private readonly Dictionary<SourceType, (MultiMesh Mesh, Source[] Items)> _sources = [];
    private readonly Dictionary<BuildingType, MultiMesh> _buildings = [];
    private ShaderMaterial _material = null!;

    public void Setup(Match match, PlanetView planet)
    {
        (_match, _planet) = (match, planet);
        _material = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/props.gdshader") };
        foreach (var kind in match.Rules.Sources)
        {
            var items = match.Sources.All.Where(s => s.Type == kind).ToArray();
            _sources[kind] = (AddMesh(PlaceholderMesh.Of(kind), items.Length), items);
        }
        foreach (var kind in match.Rules.Buildings)
        {
            _buildings[kind] = AddMesh(PlaceholderMesh.Of(kind), 0);
            _ghostNodes[kind] = AddSingle(PlaceholderMesh.Of(kind));
        }
        var flag = PlaceholderMesh.Flag();
        _flags = AddMesh(flag, 0);
        _ghostFlag = AddSingle(flag);
        FlagHeight = flag.GetAabb().End.Y * _look.FlagSize;
        Refresh();
    }

    private MultiMeshInstance3D AddSingle(Mesh mesh)
    {
        var one = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = mesh, InstanceCount = 1 };
        var node = new MultiMeshInstance3D { Multimesh = one, MaterialOverride = _material, CustomAabb = GroundView.Everywhere, Visible = false };
        AddChild(node);
        return node;
    }

    private readonly Dictionary<BuildingType, MultiMeshInstance3D> _ghostNodes = [];
    private MultiMeshInstance3D _ghostFlag = null!;
    private MultiMesh _flags = null!;

    public float FlagHeight { get; private set; }

    /// <summary>Drawn in another colour, with the buildings that chose it.</summary>
    public Flag? Chosen { get; set; }

    private MultiMesh AddMesh(Mesh mesh, int count)
    {
        var many = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = mesh, InstanceCount = count };
        AddChild(new MultiMeshInstance3D { Multimesh = many, MaterialOverride = _material, CustomAabb = GroundView.Everywhere });
        return many;
    }

    /// <summary>Follows the simulation. Sources change slowly, so a few times a second is enough.</summary>
    public void Refresh()
    {
        var world = _match.World;
        foreach (var (kind, (mesh, items)) in _sources)
        {
            var buffer = new float[items.Length * 16];
            float empty = Look.Now.Sources.FirstOrDefault(s => s.Source == kind.Id)?.EmptySize ?? 1;
            for (int i = 0; i < items.Length; i++)
            {
                var source = items[i];
                // Half eaten things look smaller, and an empty tree is a sapling.
                float fullness = (float)source.Amount / kind.Amount, size = Mathf.Lerp(empty, 1f, Mathf.Sqrt(fullness));
                size *= _look.SizeLeast + _look.SizeSpread * ((source.Cell * 7919L % 101) / 101f);
                bool drowned = world.Water.IsDeep(source.Cell);
                Fill(buffer.AsSpan(i * 16, 16), source.Cell, drowned ? 0 : size, source.Cell % 628 / 100f, Colors.White);
            }
            if (items.Length > 0) mesh.Buffer = buffer;
        }
        foreach (var (kind, mesh) in _buildings)
        {
            var standing = _match.Buildings.All.Where(b => b.Type == kind && !b.Gone).ToArray();
            var marks = standing.SelectMany(b => Marks(b).Select(cell => (Building: b, Cell: cell))).ToArray();
            if (mesh.InstanceCount != marks.Length) mesh.InstanceCount = marks.Length;
            var buffer = new float[marks.Length * 16];
            for (int i = 0; i < marks.Length; i++)
            {
                var (b, cell) = marks[i];
                float progress = _look.SiteWoodShare * (b.Type.Wood == 0 ? 1f : (float)b.Wood / b.Type.Wood) + (1 - _look.SiteWoodShare) * Math.Min(1f, (float)b.Work / Match.TicksPerSecond / b.Type.BuildSeconds);
                var colour = _look.Tribes[b.Owner % _look.Tribes.Length].Darkened(_look.DamageDarkens * (1 - (float)b.Health / kind.Health));
                bool rises = b.IsSite && b.Digging == null;
                if (rises) colour = colour.Lerp(_look.Site, _look.SiteBlend);
                if (Chosen != null && b.Flag == Chosen) colour = colour.Lerp(_look.Chosen, _look.ChosenBlend);
                Fill(buffer.AsSpan(i * 16, 16), cell, 1, 0, colour, rises ? Mathf.Lerp(_look.SiteLowest, 1f, progress) : 1);
            }
            if (marks.Length > 0) mesh.Buffer = buffer;
        }
    }

    /// <summary>Where the model of a building goes: once in the middle, or on every cell it still has to dig.</summary>
    private static IEnumerable<int> Marks(Building building) =>
        building.Digging is { } way ? way.Cells.Skip(way.Dug * (way.Cells.Count / way.Rows)) : [building.Cell];

    private void Fill(Span<float> row, int cell, float size, float turn, Color colour, float rise = 1)
    {
        var world = _match.World;
        float c = Mathf.Cos(turn) * size, s = Mathf.Sin(turn) * size;
        row[0] = c; row[1] = 0; row[2] = s; row[3] = world.XOf(cell);
        row[4] = 0; row[5] = size * rise; row[6] = 0; row[7] = world.Height(cell) / 10f;
        row[8] = -s; row[9] = 0; row[10] = c; row[11] = world.ZOf(cell);
        row[12] = colour.R; row[13] = colour.G; row[14] = colour.B; row[15] = colour.A;
    }

    /// <summary>Draws the flags of one player: the others keep theirs to themselves.</summary>
    public void ShowFlags(int player)
    {
        var own = _match.Flags.All.Where(f => f.Owner == player).ToArray();
        if (_flags.InstanceCount != own.Length) _flags.InstanceCount = own.Length;
        if (own.Length == 0) return;
        var buffer = new float[own.Length * 16];
        for (int i = 0; i < own.Length; i++)
            Fill(buffer.AsSpan(i * 16, 16), own[i].Cell, _look.FlagSize, 0, own[i] == Chosen ? _look.Chosen : _look.Tribes[player % _look.Tribes.Length]);
        _flags.Buffer = buffer;
    }

    /// <summary>Previews a flag under the pointer.</summary>
    public void ShowGhostFlag(int? cell)
    {
        _ghostFlag.Visible = cell != null;
        if (cell is not { } shown) return;
        var row = new float[16];
        Fill(row, shown, _look.FlagSize, 0, new Color(_look.CanPlace, _look.GhostGlow));
        _ghostFlag.Multimesh.Buffer = row;
    }

    /// <summary>Previews a building under the pointer, green where it can stand and red where it cannot.</summary>
    public void ShowGhost(BuildingType? kind, int cell, int player)
    {
        foreach (var (k, node) in _ghostNodes) node.Visible = k == kind;
        if (kind is not { } shown) return;
        // For something that digs, the whole way it would open.
        int[] cells = shown.Digs is { } digs && Digging.Plan(_match.World, digs, cell) is { } way ? [.. way.Cells] : [cell];
        var colour = new Color(_match.CanBuild(player, shown, cell) ? _look.CanPlace : _look.CannotPlace, _look.GhostGlow);
        var rows = new float[cells.Length * 16];
        for (int i = 0; i < cells.Length; i++) Fill(rows.AsSpan(i * 16, 16), cells[i], 1, 0, colour);
        var mesh = _ghostNodes[shown].Multimesh;
        if (mesh.InstanceCount != cells.Length) mesh.InstanceCount = cells.Length;
        mesh.Buffer = rows;
    }
}
