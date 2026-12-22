using Godot;
using GohanMod.GohanCode.Growth;
using GohanMod.GohanCode.Presentation;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.ControllerInput;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Relics;
using MegaCrit.Sts2.Core.Runs;

namespace GohanMod.GohanCode.Future;

[HarmonyPatch]
public static class GohanTimeMachineClickPatch
{
    [HarmonyPostfix]
    [HarmonyPatch(typeof(NClickableControl), nameof(NClickableControl._GuiInput))]
    public static void Postfix(NClickableControl __instance, InputEvent inputEvent)
    {
        if (inputEvent is InputEventMouseButton { ButtonIndex: MouseButton.Right, Pressed: true }
            && __instance is NRelicInventoryHolder { Relic.Model: TimeMachine relic })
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
            || viewport.GuiGetFocusOwner() is not NRelicInventoryHolder { Relic.Model: TimeMachine relic }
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
        if (__instance.Relic.Model is TimeMachine)
        {
            GohanControllerUi.AddFocusGlyph(__instance, MegaInput.confirm, Control.LayoutPreset.CenterBottom,
                new Vector2(-11f, 0f), 22f);
        }
    }

    private static void TryActivate(TimeMachine relic)
    {
        if (!LocalContext.IsMe(relic.Owner)
            || !GohanGrowth.IsGohan(relic.Owner)
            || !CombatManager.Instance.IsInProgress
            || relic.UsedThisCombat
            || relic.RequestPending
            || GohanFuture.IsActive(relic.Owner.Creature))
        {
            return;
        }

        relic.RequestPending = true;
        RunManager.Instance.ActionQueueSynchronizer.RequestEnqueue(new GohanFutureEnterAction(relic.Owner));
    }
}
