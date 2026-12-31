using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.GameContent.UI.Elements;
using Terraria.GameContent.UI.States;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.Config;
using Terraria.ModLoader.Config.UI;
using Terraria.ModLoader.UI;
using Terraria.ModLoader.UI.Elements;
using Terraria.UI;

namespace BossAIChoice;

/// <summary>The options of a boss on the settings page: those of its field, and behind them what add-ons bring for it.</summary>
/// <param name="config">The copy that the page works on.</param>
/// <param name="field">The field of the boss.</param>
/// <param name="added">For all bosses.</param>
/// <param name="text">Returns a text of ours by its key, with the values put in.</param>
internal sealed class ChoiceRow(ChoiceConfig config, PropertyFieldWrapper field, IEnumerable<AddedAI> added, Func<string, object[], string> text)
{
    readonly Array _own = Enum.GetValues(field.Type);
    readonly AddedAI[] _added = [.. added.Where(ai => ai.Boss == field.Name)];

    public int Count => _own.Length + _added.Length;

    /// <summary>The option that counts, or -1 when the field has a number that is none.</summary>
    public int Current => Array.FindIndex(_added, ai => ai.Id == config.AddedFor(field.Name)) is >= 0 and var place ? _own.Length + place : Array.IndexOf(_own, field.GetValue(config));

    /// <summary>The id of an AI that was chosen, but whose add-on is not loaded. Null when there is none.</summary>
    public string Missing => config.AddedFor(field.Name) is { } id && !Array.Exists(_added, ai => ai.Id == id) ? id : null;

    public string Label(int option) => option < _own.Length ? text($"Configs.{field.Type.Name}.{_own.GetValue(option)}.Label", []) : _added[option - _own.Length].DisplayName.Value;

    public string Tooltip(int option) => option < _own.Length ? text($"Configs.{field.Type.Name}.{_own.GetValue(option)}.Tooltip", []) : _added[option - _own.Length].Tooltip.Value;

    public void Choose(int option)
    {
        if (option < _own.Length)
        {
            field.SetValue(config, _own.GetValue(option));
            config.SetAdded(field.Name, null);
            return;
        }
        // The field stays as it is. It counts again when the add-on is gone.
        config.SetAdded(field.Name, _added[option - _own.Length].Id);
    }
}

/// <summary>
/// The row of a boss on the settings page. The game's own row has only the options of the enum, and its class is not public. So this
/// one does the same with the same parts, for as many options as <see cref="ChoiceRow"/> has.
/// </summary>
internal sealed class ChoiceElement : ConfigElement
{
    const float Closed = 30;

    ChoiceRow _row;
    UIAutoScaleTextTextPanel<string> _button;
    UIPanel _panel;
    UIGrid _list;
    UIAutoScaleTextTextPanel<string>[] _options;
    bool _isOpen, _isOutdated;

    public override void OnBind()
    {
        base.OnBind();
        _row = new ChoiceRow((ChoiceConfig)Item, MemberInfo, ModContent.GetInstance<ChoiceSystem>().Added, Text);

        _button = new UIAutoScaleTextTextPanel<string>(Chosen);
        _button.SetPadding(0);
        _button.Width.Set(156, 0);
        _button.UseInnerDimensions = true;
        _button.PaddingLeft = 36;
        _button.PaddingRight = 6;
        _button.Height.Set(30, 0);
        _button.Left.Set(-4, 0);
        _button.HAlign = 1;
        _button.OnLeftClick += (_, _) => (_isOpen, _isOutdated) = (!_isOpen, true);
        Append(_button);
        _button.Append(new UIImage(UICommon.DropdownIconTexture) { MarginLeft = -36, MarginTop = 0, RemoveFloatingPointsFromDrawPosition = true });

        _panel = new UIPanel
        {
            Top = new StyleDimension(30, 0),
            Width = new StyleDimension(-8, 1),
            Left = new StyleDimension(4, 0),
            BackgroundColor = Color.CornflowerBlue,
            // Four in each line.
            Height = new StyleDimension(19 + (_row.Count + 3) / 4 * 35, 0),
        };
        // Without a method of its own, the list would sort them.
        _list = new UIGrid { Width = new StyleDimension(0, 1), Height = new StyleDimension(30, 1), ManualSortMethod = _ => { } };
        _panel.Append(_list);

        var ofBoss = TooltipFunction;
        TooltipFunction = () => TooltipUnderMouse(ofBoss?.Invoke());
    }

    string Chosen => _row.Current is >= 0 and var option ? _row.Label(option) : Language.GetTextValue("tModLoader.ModConfigUnknownEnum");

    string TooltipUnderMouse(string ofBoss)
    {
        if (_panel.IsMouseHovering)
            return Array.FindIndex(_options, option => option.IsMouseHovering) is >= 0 and var hovered ? _row.Tooltip(hovered) : "";
        string tooltip = !_button.IsMouseHovering ? ofBoss : _row.Current is >= 0 and var current ? _row.Tooltip(current) : Chosen;
        return _row.Missing is not { } missing ? tooltip : string.Join("\n", new[] { tooltip, Text("Reasons.AddonMissing", missing) }.Where(line => !string.IsNullOrEmpty(line)));
    }

    // Not in the click itself: that comes while the game goes through the parts of the page.
    public override void Update(GameTime gameTime)
    {
        base.Update(gameTime);
        if (!_isOutdated)
            return;
        _isOutdated = false;
        if (_isOpen)
        {
            if (_options == null)
                _list.AddRange(_options = [.. Enumerable.Range(0, _row.Count).Select(OptionFor)]);
            Append(_panel);
        }
        else
        {
            // Once it is out, nobody tells the row any more that the mouse has left.
            _panel.MouseOut(new UIMouseEvent(_panel, new Vector2(Main.mouseX, Main.mouseY)));
            _panel.Remove();
        }
        float height = _isOpen ? Closed + _panel.Height.Pixels + 4 : Closed;
        Height.Set(height, 0);
        if (Parent is UISortableElement)
            Parent.Height.Pixels = height;
        _button.SetText(Chosen);
    }

    UIAutoScaleTextTextPanel<string> OptionFor(int option)
    {
        var button = new UIAutoScaleTextTextPanel<string>(_row.Label(option));
        button.Width.Set(120, 0);
        button.Height.Set(30, 0);
        button.OnLeftClick += (_, _) =>
        {
            _row.Choose(option);
            ConfigManager.SetPendingChanges();
            (_isOpen, _isOutdated) = (false, true);
        };
        return button;
    }

    static string Text(string key, params object[] args) => ModContent.GetInstance<BossAIChoiceMod>().GetLocalization(key).Format(args);
}
