using Godot;
using GohanMod.GohanCode.Growth;
using GohanMod.GohanCode.Potential;
using GohanMod.GohanCode.Powers;
using GohanMod.GohanCode.Presentation;
using BaseLib.BaseLibScenes;
using HarmonyLib;
using MegaCrit.Sts2.Core.ControllerInput;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.Rewards;
using MegaCrit.Sts2.Core.Nodes.Screens;
using MegaCrit.Sts2.Core.Nodes.Screens.ScreenContext;

namespace GohanMod.GohanCode.Rewards;

/// <summary>
/// 奖励界面里把「学习 / 锻炼」那组链式奖励藏起来，换成奖励框左右两张大卡片，下方写路线说明。
/// 卡片外观在 GohanGrowthChoiceCard，这里填内容、接点击和手柄。
/// 点卡片就是点原来那一行（领取、联机同步、存档全走原版流程），这里只管显示。
/// </summary>
[HarmonyPatch(typeof(NCustomLinkedRewardSet), nameof(NCustomLinkedRewardSet._Ready))]
public static class GohanGrowthChoicePanel
{
    internal const string NodeName = "GohanGrowthChoice";
    private const int MaxWaitFrames = 30;
    private static readonly Vector2 CardSize = GohanGrowthChoiceCard.Size;
    private static readonly Color Cream = GohanGrowthChoiceCard.Cream;
    private static readonly Color Gold = GohanGrowthChoiceCard.Gold;

    private static readonly AccessTools.FieldRef<NCustomLinkedRewardSet, NRewardsScreen> OwnerScreen =
        AccessTools.FieldRefAccess<NCustomLinkedRewardSet, NRewardsScreen>("_rewardsScreen");

    // 挂在 BaseLib 链式奖励组件自己的 _Ready 上：它一进场景就接手，不赌奖励界面的时机。
    [HarmonyPostfix]
    public static void Postfix(NCustomLinkedRewardSet __instance)
    {
        if (__instance.CustomLinkedRewardSet?.Rewards.Any(r => r is GohanStudyReward) != true)
        {
            return;
        }

        var screen = OwnerScreen(__instance);
        if (screen == null || screen.GetNodeOrNull(NodeName) != null)
        {
            GD.Print($"[Gohan][GrowthPanel] skip: screen={(screen == null ? "null" : "has panel")}");
            return;
        }

        var player = __instance.CustomLinkedRewardSet.Rewards[0].Player;
        __instance.Visible = false;
        var root = new Control { Name = NodeName, MouseFilter = Control.MouseFilterEnum.Ignore };
        root.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        screen.AddChild(root);
        __instance.Connect(NCustomLinkedRewardSet.SignalName.RewardClaimed, Callable.From<NCustomLinkedRewardSet>(_ => FadeOut(root)));
        GD.Print("[Gohan][GrowthPanel] set found, hidden; waiting for buttons");
        WaitAndBuild(screen, root, __instance, player, MaxWaitFrames);
    }

    // 组件里的两行按钮也是 AddChildSafely 推迟加的，逐帧等到齐、布局完再摆卡片。
    private static void WaitAndBuild(NRewardsScreen screen, Control root, NCustomLinkedRewardSet set, Player player, int framesLeft)
    {
        if (!GodotObject.IsInstanceValid(root) || !GodotObject.IsInstanceValid(set) || !screen.IsInsideTree())
        {
            return;
        }

        var buttons = set.FindChildren("*", "", true, false).OfType<NRewardButton>().ToList();
        var study = buttons.FirstOrDefault(b => b.Reward is GohanStudyReward);
        var train = buttons.FirstOrDefault(b => b.Reward is GohanTrainReward);
        if (study == null || train == null)
        {
            if (framesLeft > 0)
            {
                screen.GetTree().ProcessFrame += Once(() => WaitAndBuild(screen, root, set, player, framesLeft - 1));
                return;
            }

            GD.PrintErr($"[Gohan][GrowthPanel] buttons never appeared (found {buttons.Count}); showing original set");
            set.Visible = true;
            root.QueueFree();
            return;
        }

        Build(screen, root, set, player, study, train);
    }

    private static void PlaceNoteLater(Control note, float x, float screenBottom, int frames)
    {
        if (!GodotObject.IsInstanceValid(note))
        {
            return;
        }

        if (frames > 0)
        {
            note.GetTree().ProcessFrame += Once(() => PlaceNoteLater(note, x, screenBottom, frames - 1));
            return;
        }

        note.Size = new Vector2(note.Size.X, 0f);
        note.Position = new Vector2(x, screenBottom - note.GetCombinedMinimumSize().Y - 28f);
        note.Modulate = Colors.White;
        GD.Print($"[Gohan][GrowthPanel] note placed at {note.Position}, size {note.GetCombinedMinimumSize()}");
    }

    private static System.Action Once(System.Action action)
    {
        var tree = (SceneTree)Engine.GetMainLoop();
        System.Action wrapper = null;
        wrapper = () =>
        {
            tree.ProcessFrame -= wrapper;
            action();
        };
        return wrapper;
    }

    private static void Build(NRewardsScreen screen, Control root, NCustomLinkedRewardSet set, Player player, NRewardButton study, NRewardButton train)
    {
        var window = (screen.GetNodeOrNull<Control>("Rewards") ?? set.GetParent<Control>()).GetGlobalRect();
        var font = FindFont(screen);

        var top = window.Position.Y + (window.Size.Y - CardSize.Y) / 2f - 20f;
        var left = MakeCard(font, GohanAssets.RewardStudyIcon, 0.25f, "GOHANMOD-GOHAN_GROWTH_STUDY",
            GohanGrowth.GetBaseStudy(player), GohanGrowth.GetStudyOffer(player), study);
        left.Position = new Vector2(window.Position.X - CardSize.X - 36f, top);
        var right = MakeCard(font, GohanAssets.RewardTrainIcon, 0.2f, "GOHANMOD-GOHAN_GROWTH_TRAIN",
            GohanGrowth.GetTrain(player), GohanGrowth.GetTrainOffer(player), train);
        right.Position = new Vector2(window.End.X + 36f, top);
        root.AddChild(left);
        root.AddChild(right);
        GohanGrowthChoicePanelOverlay.UpdateNavigation(screen);

        // 规则说明放在屏幕最底部的一条暗色底板上，不压血条和奖励框。
        var screenSize = screen.GetViewportRect().Size;
        var noteWidth = right.Position.X + CardSize.X - left.Position.X;
        var note = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        note.AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = new Color(0.04f, 0.07f, 0.09f, 0.78f),
            BorderColor = Gold with { A = 0.45f },
            BorderWidthTop = 2,
            BorderWidthBottom = 2,
            CornerRadiusTopLeft = 12,
            CornerRadiusTopRight = 12,
            CornerRadiusBottomLeft = 12,
            CornerRadiusBottomRight = 12,
            ContentMarginLeft = 28,
            ContentMarginRight = 28,
            ContentMarginTop = 12,
            ContentMarginBottom = 14,
        });
        var lines = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        lines.AddThemeConstantOverride("separation", 6);
        note.AddChild(lines);
        var head = GohanGrowthChoiceCard.MakeLabel(font, Loc("GOHANMOD-GOHAN_GROWTH_NOTE_HEAD"), 22, Gold);
        head.HorizontalAlignment = HorizontalAlignment.Center;
        head.AddThemeConstantOverride("outline_size", 4);
        lines.AddChild(head);
        var rule = GohanGrowthChoiceCard.MakeLabel(font, Loc("GOHANMOD-GOHAN_GROWTH_NOTE", GohanBalance.RouteDiffThreshold,GohanBalance.StudyPerMaxEnergy), 18, Cream.Darkened(0.08f));
        rule.HorizontalAlignment = HorizontalAlignment.Center;
        rule.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        rule.AddThemeConstantOverride("outline_size", 0);
        rule.AddThemeConstantOverride("line_spacing", 4);
        lines.AddChild(rule);
        // 自动换行的标签在第一帧没有宽度，会按一行一个字把高度撑满屏；先给定宽，等排版完再按实际高度贴底。
        rule.CustomMinimumSize = new Vector2(noteWidth - 56f, 0f);
        head.CustomMinimumSize = new Vector2(noteWidth - 56f, 0f);
        note.Modulate = Colors.Transparent;
        root.AddChild(note);
        note.Position = new Vector2(left.Position.X, screenSize.Y);
        note.Size = new Vector2(noteWidth, 0f);
        PlaceNoteLater(note, left.Position.X, screenSize.Y, 2);

        root.Modulate = new Color(1, 1, 1, 0);
        root.CreateTween().TweenProperty(root, "modulate:a", 1f, 0.25f);
        GD.Print($"[Gohan][GrowthPanel] built cards, window={window}");
    }

    private static Button MakeCard(Font font, string imagePath, float cropX, string locPrefix, int current,
        GohanGrowthBonus bonus, NRewardButton target)
    {
        // 比克的试炼翻倍时，永久收益第一项的「+1」换成「+2」，底下注明是负重披风。
        var doubled = Trial.GohanWeightedCape.HasDoubleGrowth(target.Reward.Player);
        var bodyText = Loc(locPrefix + "_BODY");
        var plus = bodyText.IndexOf("+1", StringComparison.Ordinal);
        if (doubled && plus >= 0)
        {
            bodyText = bodyText.Remove(plus, 2).Insert(plus, "+2");
        }

        var nowText = Loc(locPrefix + "_NOW", current);
        var card = GohanGrowthChoiceCard.Create(font, imagePath, cropX, Loc(locPrefix + "_TITLE"), bodyText,
            doubled ? nowText + "  ·  " + Loc("GOHANMOD-GOHAN_GROWTH_CAPE") : nowText, doubled,
            BonusIconPath(bonus), Loc(bonus.LocKey() + "_TITLE"), Loc(bonus.LocKey() + "_DESC", bonus.DescArgs()));

        GohanControllerUi.BindSelect(card);
        GohanControllerUi.AddFocusGlyph(card, MegaInput.select, Control.LayoutPreset.TopRight, new Vector2(-52f, 22f), 32f);
        card.Pressed += () =>
        {
            if (!GodotObject.IsInstanceValid(target))
            {
                return;
            }

            foreach (var other in card.GetParent().GetChildren().OfType<Button>())
            {
                other.Disabled = true;
            }

            TaskHelper.RunSafely((Task)AccessTools.Method(typeof(NRewardButton), "GetReward").Invoke(target, null));
        };
        return card;
    }

    private static string BonusIconPath(GohanGrowthBonus bonus) => bonus switch
    {
        GohanGrowthBonus.Prep => GohanAssets.EnergyIconBig,
        GohanGrowthBonus.Reading => ModelDb.Power<DrawCardsNextTurnPower>().ResolvedBigIconPath,
        GohanGrowthBonus.Insight => ModelDb.Power<EnergyNextTurnPower>().ResolvedBigIconPath,
        GohanGrowthBonus.Solve => ModelDb.Power<ProblemSolvingPower>().ResolvedBigIconPath,
        GohanGrowthBonus.Strength => ModelDb.Power<StrengthPower>().ResolvedBigIconPath,
        GohanGrowthBonus.Reflex => ModelDb.Power<DexterityPower>().ResolvedBigIconPath,
        GohanGrowthBonus.Sparring => ModelDb.Power<BlockNextTurnPower>().ResolvedBigIconPath,
        _ => ModelDb.Power<PotentialPower>().ResolvedBigIconPath,
    };

    private static void FadeOut(Control root)
    {
        if (!GodotObject.IsInstanceValid(root))
        {
            return;
        }

        var tween = root.CreateTween();
        tween.TweenProperty(root, "modulate:a", 0f, 0.2f);
        tween.TweenCallback(Callable.From(root.QueueFree));
    }

    // 借原版奖励按钮上的字体（自带中日韩字形回退）。
    private static Font FindFont(Node set)
    {
        foreach (var node in set.FindChildren("*", "", true, false))
        {
            switch (node)
            {
                case RichTextLabel rich:
                    return rich.GetThemeFont("normal_font");
                case Label label:
                    return label.GetThemeFont("font");
            }
        }

        return null;
    }

    private static string Loc(string key, params object[] args)
    {
        var text = new LocString("gameplay_ui", key).GetRawText();
        return args.Length == 0 ? text : string.Format(text, args);
    }
}

// 面板挂在奖励界面根下，不跟原版奖励框一起淡出；被游戏结束等覆盖层盖住时一起藏起来。
[HarmonyPatch(typeof(NRewardsScreen))]
public static class GohanGrowthChoicePanelOverlay
{
    private static readonly AccessTools.FieldRef<NRewardsScreen, List<Control>> RewardButtons =
        AccessTools.FieldRefAccess<NRewardsScreen, List<Control>>("_rewardButtons");

    [HarmonyPostfix]
    [HarmonyPatch("UpdateScreenState")]
    internal static void UpdateNavigation(NRewardsScreen __instance)
    {
        var panel = __instance.GetNodeOrNull<Control>(GohanGrowthChoicePanel.NodeName);
        if (panel == null || panel.GetChildCount() < 2)
        {
            return;
        }

        var buttons = RewardButtons(__instance);
        var index = buttons.FindIndex(IsGrowthSet);
        if (index < 0)
        {
            return;
        }

        var study = panel.GetChild<Button>(0);
        var train = panel.GetChild<Button>(1);
        study.FocusNeighborRight = train.GetPath();
        study.FocusNeighborLeft = study.GetPath();
        train.FocusNeighborLeft = study.GetPath();
        train.FocusNeighborRight = train.GetPath();
        study.FocusNeighborTop = study.GetPath();
        train.FocusNeighborTop = train.GetPath();
        study.FocusNeighborBottom = study.GetPath();
        train.FocusNeighborBottom = train.GetPath();
        if (index > 0)
        {
            var previous = buttons[index - 1];
            study.FocusNeighborTop = train.FocusNeighborTop = previous.GetPath();
            previous.FocusNeighborBottom = study.GetPath();
        }

        if (index + 1 < buttons.Count)
        {
            var next = buttons[index + 1];
            study.FocusNeighborBottom = train.FocusNeighborBottom = next.GetPath();
            next.FocusNeighborTop = study.GetPath();
        }

        if (panel.IsVisibleInTree() && NControllerManager.Instance.IsUsingDirectionalNavigation
            && ActiveScreenContext.Instance.IsCurrent(__instance))
        {
            var focused = __instance.GetViewport().GuiGetFocusOwner();
            var hiddenSet = buttons[index];
            if (focused == null)
            {
                __instance.DefaultFocusedControl.GrabFocus();
            }
            else if (focused == hiddenSet || hiddenSet.IsAncestorOf(focused))
            {
                study.GrabFocus();
            }
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch(nameof(NRewardsScreen.DefaultFocusedControl), MethodType.Getter)]
    private static void ReplaceDefaultFocus(NRewardsScreen __instance, ref Control __result) =>
        ReplaceHiddenFocus(__instance, ref __result);

    [HarmonyPostfix]
    [HarmonyPatch(nameof(NRewardsScreen.FocusedControlFromTopBar), MethodType.Getter)]
    private static void ReplaceTopBarFocus(NRewardsScreen __instance, ref Control __result) =>
        ReplaceHiddenFocus(__instance, ref __result);

    private static void ReplaceHiddenFocus(NRewardsScreen __instance, ref Control __result)
    {
        if (IsGrowthSet(__result)
            && __instance.GetNodeOrNull<Control>(GohanGrowthChoicePanel.NodeName) is { } panel
            && panel.GetChildCount() >= 2)
        {
            __result = panel.GetChild<Button>(0);
        }
    }

    private static bool IsGrowthSet(Control control) =>
        control is NCustomLinkedRewardSet set && set.CustomLinkedRewardSet.Rewards.Any(reward => reward is GohanStudyReward);

    [HarmonyPostfix]
    [HarmonyPatch(nameof(NRewardsScreen.AfterOverlayHidden))]
    public static void Hidden(NRewardsScreen __instance) => SetVisible(__instance, false);

    [HarmonyPostfix]
    [HarmonyPatch(nameof(NRewardsScreen.AfterOverlayShown))]
    public static void Shown(NRewardsScreen __instance)
    {
        SetVisible(__instance, true);
        UpdateNavigation(__instance);
    }

    private static void SetVisible(NRewardsScreen screen, bool visible)
    {
        if (screen.GetNodeOrNull<Control>(GohanGrowthChoicePanel.NodeName) is { } panel)
        {
            panel.Visible = visible;
        }
    }
}
