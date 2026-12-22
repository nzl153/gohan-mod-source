using Godot;
using GohanMod.GohanCode.Config;
using GohanMod.GohanCode.Growth;
using GohanMod.GohanCode.Potential;
using GohanMod.GohanCode.Presentation;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.ControllerInput;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Multiplayer.Serialization;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Relics;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;

namespace GohanMod.GohanCode.Trial;

public enum GohanTrialLevel
{
    Off,
    Wilderness,
    WeightedCape,
    SpecialBeamCannon,
}

[HarmonyPatch(typeof(RunManager), nameof(RunManager.SetUpNewSingleplayer))]
public static class GohanTrialNewRunPatch
{
    public static void Postfix(RunState state)
    {
        if (state.Players.Count != 1 || !GohanGrowth.IsGohan(state.Players[0])
            || GohanModConfig.PiccoloTrial == GohanTrialLevel.Off)
        {
            return;
        }

        var relic = (GohanWeightedCape)ModelDb.Relic<GohanWeightedCape>().ToMutable();
        relic.SetLevel((int)GohanModConfig.PiccoloTrial);
        relic.FloorAddedToDeck = 1;
        state.Players[0].AddRelicInternal(relic);
        SaveManager.Instance.MarkRelicAsSeen(relic);
    }
}

internal static class GohanTrial
{
    internal static GohanWeightedCape ActiveRelic(ICombatState state) =>
        state is { RunState.Players.Count: 1 } && state.RunState.Players[0].GetRelic<GohanWeightedCape>() is { IsActive: true } relic
            ? relic
            : null;
}

[HarmonyPatch(typeof(CombatState), nameof(CombatState.CreateCreature))]
public static class GohanTrialMonsterHpPatch
{
    public static void Postfix(CombatState __instance, Creature __result)
    {
        if (__result.Side != CombatSide.Enemy || __result.Monster == null || GohanTrial.ActiveRelic(__instance) is not { } relic)
        {
            return;
        }

        __result.SetMaxHpInternal(__result.MaxHp * (1m + relic.HpBoostIn(__instance.Encounter) / 100m));
        __result.SetCurrentHpInternal(__result.MaxHp);
    }
}

// 怪物在战斗中重设血量（孵化、换阶段、复活）走这两个命令，这里补上加成。
// SetMaxAndCurrentHp 内部会同步调用 SetMaxHp，那一次不能再乘。
[HarmonyPatch]
public static class GohanTrialMonsterHpResetPatch
{
    private static bool _skipNextSetMaxHp;

    public static IEnumerable<System.Reflection.MethodBase> TargetMethods() =>
    [
        AccessTools.Method(typeof(CreatureCmd), nameof(CreatureCmd.SetMaxAndCurrentHp)),
        AccessTools.Method(typeof(CreatureCmd), nameof(CreatureCmd.SetMaxHp)),
    ];

    public static void Prefix(System.Reflection.MethodBase __originalMethod, Creature creature, ref decimal amount)
    {
        if (__originalMethod.Name == nameof(CreatureCmd.SetMaxHp) && _skipNextSetMaxHp)
        {
            _skipNextSetMaxHp = false;
            return;
        }

        // 瀑布巨人末阶段把血量设成近乎无限，不能再乘。
        if (creature.Side != CombatSide.Enemy || creature.Monster == null || amount >= 100000000m
            || GohanTrial.ActiveRelic(creature.CombatState) is not { } relic)
        {
            return;
        }

        amount = Math.Floor(amount * (1m + relic.HpBoostIn(creature.CombatState.Encounter) / 100m));
        _skipNextSetMaxHp = __originalMethod.Name == nameof(CreatureCmd.SetMaxAndCurrentHp);
    }
}

// 实验体复活是先设血量上限、再按原始数值回血，回血量也要跟着乘。
[HarmonyPatch(typeof(CreatureCmd), nameof(CreatureCmd.Heal))]
public static class GohanTrialTestSubjectRevivePatch
{
    public static void Prefix(Creature creature, ref decimal amount)
    {
        if (creature.Monster is MegaCrit.Sts2.Core.Models.Monsters.TestSubject
            && GohanTrial.ActiveRelic(creature.CombatState) is { } relic)
        {
            amount = Math.Floor(amount * (1m + relic.HpBoostIn(creature.CombatState.Encounter) / 100m));
        }
    }
}

// 脱下披风：右键遗物，或手柄聚焦遗物后按检视键。
[HarmonyPatch]
public static class GohanTrialCapeClickPatch
{
    [HarmonyPostfix]
    [HarmonyPatch(typeof(NClickableControl), nameof(NClickableControl._GuiInput))]
    public static void Postfix(NClickableControl __instance, InputEvent inputEvent)
    {
        if (inputEvent is InputEventMouseButton { ButtonIndex: MouseButton.Right, Pressed: true }
            && __instance is NRelicInventoryHolder { Relic.Model: GohanWeightedCape relic })
        {
            TryActivate(relic);
        }
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NInputManager), nameof(NInputManager._UnhandledInput))]
    private static bool HandleController(NInputManager __instance, InputEvent inputEvent,
        Dictionary<StringName, StringName> ____controllerInputMap)
    {
        if (__instance.ControllerManager.InputType != InputType.Controller
            || !____controllerInputMap.TryGetValue(MegaInput.confirm, out var binding)
            || !NGame.IsGameFocusedWindow() || NGame.Instance.Transition.InTransition)
        {
            return true;
        }

        var pressed = inputEvent.IsActionPressed(binding);
        var viewport = __instance.GetViewport();
        if ((!pressed && !inputEvent.IsActionReleased(binding))
            || viewport.GuiGetFocusOwner() is not NRelicInventoryHolder { Relic.Model: GohanWeightedCape relic }
            || !CombatManager.Instance.IsInProgress)
        {
            return true;
        }

        // 同一实体键也会被原版转发成 endTurn。
        viewport.SetInputAsHandled();
        if (pressed)
        {
            TryActivate(relic);
        }

        return false;
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NRelicInventoryHolder), nameof(NRelicInventoryHolder._Ready))]
    private static void AddGlyph(NRelicInventoryHolder __instance)
    {
        if (__instance.Relic.Model is GohanWeightedCape { Level: >= 2 })
        {
            GohanControllerUi.AddFocusGlyph(__instance, MegaInput.confirm, Control.LayoutPreset.CenterBottom,
                new Vector2(-11f, 0f), 22f);
        }
    }

    private static void TryActivate(GohanWeightedCape relic)
    {
        if (!LocalContext.IsMe(relic.Owner) || !CombatManager.Instance.IsInProgress
            || relic.RequestPending || !relic.CanTakeOffCape)
        {
            return;
        }

        relic.RequestPending = true;
        RunManager.Instance.ActionQueueSynchronizer.RequestEnqueue(new GohanTrialCapeAction(relic.Owner));
    }
}

public sealed class GohanTrialCapeAction(Player player) : GameAction
{
    public override ulong OwnerId => player.NetId;
    public override GameActionType ActionType => GameActionType.CombatPlayPhaseOnly;

    protected override async Task ExecuteAction()
    {
        var relic = player.GetRelic<GohanWeightedCape>();
        if (relic == null)
        {
            return;
        }

        relic.RequestPending = false;
        if (!relic.CanTakeOffCape)
        {
            return;
        }

        relic.MarkCapeRemoved();
        var creature = player.Creature;
        await PotentialPower.AddAsync(new ThrowingPlayerChoiceContext(), creature, GohanWeightedCape.CapePotential, null);
    }

    protected override void CancelAction()
    {
        var relic = player.GetRelic<GohanWeightedCape>();
        if (relic != null)
        {
            relic.RequestPending = false;
        }
    }

    public override INetAction ToNetAction() => default(NetGohanTrialCapeAction);
    public override string ToString() => $"GohanTrialCapeAction {player.NetId}";
}

public struct NetGohanTrialCapeAction : INetAction, IPacketSerializable
{
    public GameAction ToGameAction(Player player) => new GohanTrialCapeAction(player);
    public void Serialize(PacketWriter writer) { }
    public void Deserialize(PacketReader reader) { }
}
