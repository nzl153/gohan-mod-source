using System.Reflection;
using BaseLib.Config;
using Godot;
using GohanMod.GohanCode.Config;
using GohanMod.GohanCode.Presentation;
using HarmonyLib;
using MegaCrit.Sts2.Core.ControllerInput;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Multiplayer.Game.Lobby;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Screens.CharacterSelect;
using GohanCharacter = GohanMod.GohanCode.Character.Gohan;

namespace GohanMod.GohanCode.Trial;

// 选人界面顶部的试炼面板（悟饭立绘在右边，左下是角色信息框，只剩信息框上方一条空白），外观是 GohanTrialWatch（赛亚超人手表）；
// 左右箭头复制自官方进阶条，复制出来的节点先改成左上角锚点再摆放。
[HarmonyPatch]
public static class GohanTrialCharacterSelectPatch
{
    private const string PanelName = "GohanTrialPanel";
    private const string ArrowKey = "gohan_trial_arrow";
    private const string UnavailableKey = "gohan_trial_panel_unavailable";
    private const string LockedColor = "#8a9a98";

    private static NCharacterSelectScreen _screen;

    public static IEnumerable<MethodBase> TargetMethods()
    {
        yield return AccessTools.Method(typeof(NCharacterSelectScreen), nameof(NCharacterSelectScreen._Ready));
        yield return AccessTools.Method(typeof(NCharacterSelectScreen), nameof(NCharacterSelectScreen.SelectCharacter));
        yield return AccessTools.Method(typeof(NCharacterSelectScreen), nameof(NCharacterSelectScreen.OnSubmenuOpened));
        yield return AccessTools.Method(typeof(NCharacterSelectScreen), "AfterInitialized");
    }

    [HarmonyPriority(Priority.Last)]
    public static void Postfix(NCharacterSelectScreen __instance)
    {
        _screen = __instance;
        if (__instance.HasMeta(UnavailableKey))
        {
            return;
        }

        var panel = __instance.GetNodeOrNull<Control>(PanelName) ?? CreatePanel(__instance);
        if (panel == null)
        {
            GD.PrintErr("[Gohan] Trial panel: ascension panel nodes or mod config unavailable; panel disabled.");
            __instance.SetMeta(UnavailableKey, true);
            return;
        }

        panel.Visible = __instance.Lobby?.NetService.Type == NetGameType.Singleplayer
            && __instance.Lobby.LocalPlayer.character is GohanCharacter;
        if (panel.Visible)
        {
            BindArrowFocus(__instance, panel.GetNode<GohanTrialWatch>("GohanTrialWatch"));
            Refresh(panel, false);
        }
    }

    // BaseLib 的自定义选人入口不走 SelectCharacter，直接改大厅角色，所以在这里也刷新一次。
    [HarmonyPatch(typeof(StartRunLobby), nameof(StartRunLobby.SetLocalCharacter))]
    private static class LobbyCharacterChangedPatch
    {
        private static void Postfix(StartRunLobby __instance)
        {
            if (_screen != null && GodotObject.IsInstanceValid(_screen) && _screen.Lobby == __instance)
            {
                GohanTrialCharacterSelectPatch.Postfix(_screen);
            }
        }
    }

    private static Control CreatePanel(NCharacterSelectScreen screen)
    {
        var ascension = screen.GetNodeOrNull<Control>("%AscensionPanel");
        var text = ascension?.GetNodeOrNull<RichTextLabel>("HBoxContainer/AscensionDescription/Description");
        var leftArrow = ascension?.GetNodeOrNull<Control>("HBoxContainer/LeftArrowContainer");
        var rightArrow = ascension?.GetNodeOrNull<Control>("HBoxContainer/RightArrowContainer");
        var config = ModConfigRegistry.Get<GohanModConfig>();
        if (text == null || leftArrow == null || rightArrow == null || config == null)
        {
            return null;
        }

        var panel = new Control
        {
            Name = PanelName,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            OffsetLeft = 0f,
            OffsetRight = GohanTrialWatch.PanelWidth,
            OffsetTop = 22f,
            OffsetBottom = 22f,
        };

        // 字体从官方进阶说明上拿，跟着游戏语言走。
        var watch = GohanTrialWatch.Create(text.GetThemeFont("normal_font"), text.GetThemeFont("bold_font"));
        panel.AddChild(watch);
        watch.LeftSlot.AddChild(CreateArrow(leftArrow, "LeftArrow", -1, panel, config));
        watch.RightSlot.AddChild(CreateArrow(rightArrow, "RightArrow", 1, panel, config));

        screen.AddChild(panel);
        return panel;
    }

    private static Control CreateArrow(Control source, string buttonName, int step, Control panel, ModConfig config)
    {
        var arrow = (Control)source.Duplicate();
        arrow.SetAnchorsPreset(Control.LayoutPreset.TopLeft);
        arrow.Position = Vector2.Zero;
        arrow.Size = new Vector2(64, 64);
        // 官方左右箭头各用一份 local_to_scene 材质，复制节点后要单独拷一份，否则悬停高亮会串到进阶条上。
        var image = arrow.GetNode<TextureRect>($"{buttonName}/TextureRect");
        image.Material = (Material)image.Material.Duplicate();
        var button = arrow.GetNode<NButton>(buttonName);
        button.Visible = true;
        button.FocusMode = Control.FocusModeEnum.All;
        button.SetMeta(ArrowKey, true);
        button.Connect(NClickableControl.SignalName.Released, Callable.From<NButton>(_ =>
        {
            GohanModConfig.PiccoloTrial = (GohanTrialLevel)(((int)GohanModConfig.PiccoloTrial + step + 4) % 4);
            config.Save();
            Refresh(panel, true);
        }));
        return arrow;
    }

    private static void BindArrowFocus(NCharacterSelectScreen screen, GohanTrialWatch watch)
    {
        var character = screen.GetNode("CharSelectButtons/ButtonContainer").GetChildren()
            .OfType<NCharacterSelectButton>().FirstOrDefault(button => button.Character is GohanCharacter);
        if (character == null)
        {
            return;
        }

        var left = watch.LeftSlot.GetChild<Control>(0).GetNode<NButton>("LeftArrow");
        var right = watch.RightSlot.GetChild<Control>(0).GetNode<NButton>("RightArrow");
        character.FocusNeighborBottom = left.GetPath();
        left.FocusNeighborTop = right.FocusNeighborTop = character.GetPath();
        left.FocusNeighborBottom = left.GetPath();
        right.FocusNeighborBottom = right.GetPath();
        left.FocusNeighborLeft = left.FocusNeighborRight = right.GetPath();
        right.FocusNeighborLeft = right.FocusNeighborRight = left.GetPath();
    }

    [HarmonyPatch(typeof(NClickableControl), nameof(NClickableControl._GuiInput))]
    private static class ArrowInputPatch
    {
        private static void Postfix(NClickableControl __instance, InputEvent inputEvent)
        {
            if ((inputEvent.IsActionPressed(MegaInput.select) || inputEvent.IsActionReleased(MegaInput.select))
                && __instance.HasMeta(ArrowKey) && __instance.HasFocus())
            {
                __instance.AcceptEvent();
            }
        }
    }

    private static string Text(string key) => new LocString("settings_ui", $"GOHANMOD-TRIAL_PANEL.{key}").GetFormattedText();

    private static string TierName(GohanTrialLevel level) =>
        new LocString("settings_ui", $"GOHANMOD-PICCOLO_TRIAL.{level}").GetFormattedText();

    private static void Refresh(Control panel, bool animate)
    {
        var level = GohanModConfig.PiccoloTrial;
        var title = $"[gold]{Text("title")}[/gold]  ·  [b]{TierName(level)}[/b]";

        string body;
        if (level == GohanTrialLevel.Off)
        {
            body = Text("off");
        }
        else
        {
            var enemy = new LocString("settings_ui", "GOHANMOD-TRIAL_PANEL.enemy");
            var boosts = GohanWeightedCape.EnemyBoosts(level);
            enemy.Add("HpBoost", boosts.Hp);
            enemy.Add("DamageBoost", boosts.Damage);
            enemy.Add("SigHp", level == GohanTrialLevel.SpecialBeamCannon ? 20 : 10);
            enemy.Add("SigDmg", level == GohanTrialLevel.SpecialBeamCannon ? 15 : 10);
            body = string.Join("\n",
                enemy.GetFormattedText(),
                Line(level, GohanTrialLevel.Wilderness, Text("reward1")),
                Line(level, GohanTrialLevel.WeightedCape, Text("reward2")),
                Line(level, GohanTrialLevel.SpecialBeamCannon, Text("reward3")),
                Line(level, GohanTrialLevel.WeightedCape, Text("cape")));
        }

        panel.GetNode<GohanTrialWatch>("GohanTrialWatch").SetLevel((int)level, title, body, animate);
    }

    private static string Line(GohanTrialLevel level, GohanTrialLevel unlockedAt, string text)
    {
        if (level >= unlockedAt)
        {
            return $"· {text}";
        }

        var locked = new LocString("settings_ui", "GOHANMOD-TRIAL_PANEL.locked");
        locked.Add("Tier", TierName(unlockedAt));
        return $"[color={LockedColor}]· {text.Replace("[gold]", "").Replace("[/gold]", "")}{locked.GetFormattedText()}[/color]";
    }
}
