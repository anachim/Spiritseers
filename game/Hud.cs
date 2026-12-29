using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Spiritseers.Simulation;
using Resource = Spiritseers.Simulation.Resource;

namespace Spiritseers.Game;

/// <summary>What the village owns at the top, what can be built at the bottom, and one line on what a click would do.</summary>
public partial class Hud : CanvasLayer
{
    private readonly HudLook _look = Look.Now.Hud;
    private readonly TextLook _texts = Look.Now.Texts;
    private readonly ResourceLook[] _resources = Look.Now.Resources;
    private BuildingLook[] _menu = [];
    private readonly Label[] _stocks = new Label[Look.Now.Resources.Length];
    private Button[] _buildButtons = [];
    private Button _demolish = null!, _flag = null!, _free = null!;
    private Label _people = null!, _alert = null!, _hint = null!, _status = null!, _help = null!;

    public event Action<BuildingType>? BuildChosen;
    public event Action? DemolishChosen, FlagChosen, FreeChosen;

    public void Setup(Rules rules)
    {
        var keys = Look.Now.Keys;
        // Only what these rules can build: other data files may have other buildings.
        _menu = Look.Now.Buildings.Where(b => rules.Buildings.Any(t => t.Id == b.Building)).ToArray();
        _buildButtons = new Button[_menu.Length];
        var top = AddBar(Control.LayoutPreset.CenterTop, Control.GrowDirection.End, out var under);
        _people = AddLabel(top);
        _free = AddButton(top, "", () => FreeChosen?.Invoke());
        _free.Name = "Free";
        _free.TooltipText = $"{_texts.IdleTip} [{keys.Idle}]";
        for (int i = 0; i < _resources.Length; i++)
        {
            _stocks[i] = AddLabel(top);
            _stocks[i].AddThemeColorOverride("font_color", _resources[i].Color);
        }
        _alert = AddLine(under, _look.Alert);

        var bottom = AddBar(Control.LayoutPreset.CenterBottom, Control.GrowDirection.Begin, out var above);
        for (int i = 0; i < _menu.Length; i++)
        {
            var entry = _menu[i];
            var type = rules.Building(entry.Building);
            _buildButtons[i] = AddButton(bottom, string.Format(_texts.BuildButton, entry.Name, type.Wood), () => BuildChosen?.Invoke(type));
            _buildButtons[i].ToggleMode = true;
            var facts = new List<string> { string.Format(_texts.BuildCost, type.Wood) };
            if (type.Places > 0) facts.Add(string.Format(_texts.BuildPlaces, type.Places));
            if (type.IsFarmed) facts.Add(string.Format(_texts.BuildFarmers, type.Farmers));
            _buildButtons[i].TooltipText = $"{entry.Name} [{entry.Key}]: {string.Join(", ", facts)}\n{entry.Description}";
        }
        _flag = AddButton(bottom, _texts.Flag, () => FlagChosen?.Invoke());
        _flag.Name = "Flag";
        _flag.ToggleMode = true;
        _flag.TooltipText = $"{_texts.FlagTip} [{keys.Flag}]";
        _demolish = AddButton(bottom, _texts.Demolish, () => DemolishChosen?.Invoke());
        _demolish.ToggleMode = true;
        _demolish.TooltipText = $"{string.Format(_texts.DemolishTip, rules.Village.DemolishReturnPercent)} [{keys.Demolish}]";
        _hint = AddLine(above, _look.Hint);

        AddOutlined(new Label { Text = string.Format(_texts.HelpHint, keys.Help), Position = new Vector2(_look.Left, _look.HelpHintTop), Modulate = new Color(Colors.White, _look.QuietOpacity) });
        _status = AddOutlined(new Label { Position = new Vector2(_look.Left, _look.StatusTop), Visible = false });
        _help = AddOutlined(new Label { Position = new Vector2(_look.Left, _look.HelpTop), Visible = false });
        _help.Text = string.Join('\n', _texts.Help.Select(keys.Fill));
    }

    public void ToggleHelp() => _help.Visible = _status.Visible = !_help.Visible;

    public void Refresh(Match match, int player, string status, string hint, BuildingType? placing, bool demolishing, bool planting)
    {
        var village = match.Villages[player];
        _people.Text = string.Format(_texts.People, village.People, village.Places);
        _free.Text = string.Format(_texts.Idle, Enumerable.Range(0, match.Workers.Count).Count(u => match.Units.Owner(u) == player && match.Workers[u].IsFree));
        for (int i = 0; i < _resources.Length; i++) _stocks[i].Text = string.Format(_texts.Stock, _resources[i].Name, village.Stock(_resources[i].Resource));
        _alert.Text = Alert(match, village, player);
        _hint.Text = hint;
        for (int i = 0; i < _menu.Length; i++) _buildButtons[i].SetPressedNoSignal(placing?.Id == _menu[i].Building);
        _demolish.SetPressedNoSignal(demolishing);
        _flag.SetPressedNoSignal(planting);
        _status.Text = status;
    }

    // Only what needs the player: people waiting for a job already show in their own counter.
    private string Alert(Match match, Village village, int player)
    {
        var own = match.Buildings.All.Where(b => b.Owner == player && !b.Gone).ToList();
        foreach (var look in _resources)
            if (!own.Any(b => b.Done && b.Type.Stores.Contains(look.Resource))) return string.Format(_texts.NoStore, look.Name.ToLower());
        if (match.Buildings.All.Any(b => b.Owner == player && b.IsSite) && !match.Workers.Where((_, u) => match.Units.Owner(u) == player).Any(w => w.IsFree || w.Job == Job.Build))
            return _texts.SiteWaits;
        if (village.People >= village.Places) return _texts.NoPlaces;
        var homes = own.Where(b => b.Done && b.Type.RaisesChildren).ToList();
        return homes.Count > 0 && homes.All(b => b.Food + village.Stock(Resource.Food) < b.Type.BirthFood) ? _texts.NeedsFood : "";
    }

    private HBoxContainer AddBar(Control.LayoutPreset place, Control.GrowDirection grow, out VBoxContainer column)
    {
        column = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        AddChild(column);
        column.SetAnchorsAndOffsetsPreset(place, Control.LayoutPresetMode.Minsize, _look.Margin);
        column.GrowHorizontal = Control.GrowDirection.Both;
        column.GrowVertical = grow;
        var look = new StyleBoxFlat { BgColor = new Color(_look.Panel, _look.PanelOpacity) };
        look.SetCornerRadiusAll(_look.Corner);
        (look.ContentMarginLeft, look.ContentMarginRight, look.ContentMarginTop, look.ContentMarginBottom) = (_look.PaddingSide, _look.PaddingSide, _look.PaddingTop, _look.PaddingTop);
        var panel = new PanelContainer { SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter };
        panel.AddThemeStyleboxOverride("panel", look);
        column.AddChild(panel);
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", _look.Separation);
        panel.AddChild(row);
        return row;
    }

    /// <summary>A line of text on the side of a bar that faces the middle of the screen.</summary>
    private Label AddLine(VBoxContainer column, Color color)
    {
        var label = Outlined(new Label { HorizontalAlignment = HorizontalAlignment.Center });
        label.AddThemeColorOverride("font_color", color);
        column.AddChild(label);
        if (column.GrowVertical == Control.GrowDirection.Begin) column.MoveChild(label, 0);
        return label;
    }

    private static Label AddLabel(Container row)
    {
        var label = new Label();
        row.AddChild(label);
        return label;
    }

    private static Button AddButton(Container row, string text, Action pressed)
    {
        // Without focus, keys keep steering the camera after a click.
        var button = new Button { Text = text, FocusMode = Control.FocusModeEnum.None };
        button.Pressed += pressed;
        row.AddChild(button);
        return button;
    }

    private Label AddOutlined(Label label)
    {
        AddChild(Outlined(label));
        return label;
    }

    private Label Outlined(Label label)
    {
        label.AddThemeColorOverride("font_outline_color", Colors.Black);
        label.AddThemeConstantOverride("outline_size", _look.Outline);
        return label;
    }
}
