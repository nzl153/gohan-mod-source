using Godot;
using GohanMod.GohanCode.Future;
using GohanMod.GohanCode.Growth;
using GohanMod.GohanCode.Potential;
using GohanMod.GohanCode.Powers;
using GohanMod.GohanCode.Presentation;
using HarmonyLib;
using MegaCrit.Sts2.Core.ControllerInput;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.HoverTips;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Screens.ScreenContext;

namespace GohanMod.GohanCode.Patches;

/// <summary>悟饭的能量球上方挂潜力封印（未来悟饭时改显示决意）、右边挂狂暴条，跟着能量球一起进出场。</summary>
[HarmonyPatch(typeof(NEnergyCounter), nameof(NEnergyCounter._Ready))]
public static class GohanHudPatch
{
    [HarmonyPostfix]
    public static void Postfix(NEnergyCounter __instance, Player ____player)
    {
        if (__instance.SceneFilePath != GohanAssets.EnergyCounterScene)
        {
            return;
        }

        var font = __instance.FindChildren("*", "Label", true, false).OfType<Label>().FirstOrDefault()?.GetThemeFont("font");
        var seal = GohanPotentialSeal.Create(font);
        seal.Position = new Vector2(-31f, -175f);
        var gauge = GohanRageGauge.Create(font);
        gauge.Position = new Vector2(136f, -14f);
        gauge.Visible = false;
        __instance.AddChild(seal);
        __instance.AddChild(gauge);
        var driver = new GohanHudDriver { Player = ____player, Seal = seal, Gauge = gauge };
        __instance.AddChild(driver);

        BindTips(seal, driver.SealTips);
        BindTips(gauge, driver.GaugeTips);
    }

    private static void BindTips(Control control, Func<IEnumerable<IHoverTip>> tips)
    {
        void Show() => NHoverTipSet.CreateAndShow(control, tips(), HoverTipAlignment.Right);
        void Hide() => NHoverTipSet.Remove(control);

        control.MouseFilter = Control.MouseFilterEnum.Pass;
        control.MouseEntered += Show;
        control.MouseExited += Hide;
        control.FocusEntered += Show;
        control.FocusExited += Hide;
    }
}

public sealed partial class GohanHudDriver : Node
{
    public Player Player;
    public GohanPotentialSeal Seal;
    public GohanRageGauge Gauge;

    private NCombatRoom _room;
    private Control _creatureHitbox;

    public override void _Ready()
    {
        _room = NCombatRoom.Instance;
        _creatureHitbox = _room?.GetCreatureNode(Player.Creature)?.Hitbox;
        if (_creatureHitbox == null)
        {
            return;
        }

        Seal.FocusNeighborTop = Seal.FocusNeighborLeft = Seal.GetPath();
        Seal.FocusNeighborRight = Gauge.GetPath();
        Gauge.FocusNeighborTop = Gauge.FocusNeighborRight = Gauge.GetPath();
        Gauge.FocusNeighborLeft = Seal.GetPath();
        Seal.FocusNeighborBottom = Gauge.FocusNeighborBottom = _creatureHitbox.GetPath();
        _creatureHitbox.GuiInput += FocusSeal;
    }

    public override void _ExitTree()
    {
        if (IsInstanceValid(_creatureHitbox))
        {
            _creatureHitbox.GuiInput -= FocusSeal;
        }
    }

    private void FocusSeal(InputEvent input)
    {
        if (_creatureHitbox.HasFocus() && Seal.FocusMode == Control.FocusModeEnum.All
            && input.IsActionPressed(MegaInput.up))
        {
            _creatureHitbox.AcceptEvent();
            Seal.GrabFocus();
        }
    }

    public IEnumerable<IHoverTip> SealTips() =>
        Player != null && GohanFuture.IsActive(Player.Creature) ? TipsOf<ResolvePower>() : TipsOf<PotentialPower>();

    public IEnumerable<IHoverTip> GaugeTips() =>
        Player?.Creature.HasPower<GohanRagePower>() == true ? TipsOf<GohanRagePower>() : TipsOf<GriefPower>();

    // 只弹这个能力自己的说明（带当前层数），不带它附带的卡牌提示；没有这个能力时用静态说明。
    private IEnumerable<IHoverTip> TipsOf<T>() where T : PowerModel =>
        [Player?.Creature.GetPower<T>()?.HoverTips.FirstOrDefault() ?? HoverTipFactory.FromPower<T>()];

    public override void _Process(double delta)
    {
        var creature = Player?.Creature;
        if (creature == null)
        {
            return;
        }

        var navigable = IsInstanceValid(_creatureHitbox)
            && _creatureHitbox.FocusMode == Control.FocusModeEnum.All
            && NControllerManager.Instance.IsUsingDirectionalNavigation
            && ActiveScreenContext.Instance.IsCurrent(_room)
            && !_room.Ui.Hand.InCardPlay && !_room.Ui.Hand.IsInCardSelection;
        Seal.FocusMode = Gauge.FocusMode = navigable ? Control.FocusModeEnum.All : Control.FocusModeEnum.None;

        var future = GohanFuture.IsActive(creature);
        Seal.SetFuture(future);
        if (future)
        {
            Seal.SetState(ResolvePower.Get(creature), GohanBalance.FutureSuperSaiyanResolveThreshold, GohanBalance.FutureLastHopeResolveThreshold);
        }
        else
        {
            Seal.SetState(PotentialPower.Get(creature), GohanBalance.AwakenThreshold, PotentialTrackerPower.BurstThresholdFor(creature));
        }

        var rage = creature.GetPower<GohanRagePower>();
        if (rage != null)
        {
            SetGaugeVisible(!creature.HasPower<BeastFormPower>());

            Gauge.SetGriefMode(false, 0);
            Gauge.SetState(rage.Amount, GohanBalance.BeastRageThreshold);
            return;
        }

        // 沙鲁期没有狂暴，这根条借给悲愤。
        SetGaugeVisible(GohanGrowth.GetAge(Player) == GohanAge.Cell && !future);
        if (Gauge.Visible)
        {
            Gauge.SetGriefMode(true, GohanBalance.GriefTearThreshold);
            Gauge.SetState(creature.GetPower<GriefPower>()?.Amount ?? 0, GohanBalance.GriefTearThreshold);
        }
    }

    private void SetGaugeVisible(bool visible)
    {
        if (!visible && Gauge.HasFocus())
        {
            Seal.GrabFocus();
        }

        Gauge.Visible = visible;
        if (!visible)
        {
            NHoverTipSet.Remove(Gauge);
        }
    }
}
