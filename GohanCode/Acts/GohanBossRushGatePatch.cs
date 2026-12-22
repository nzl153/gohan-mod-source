#nullable enable
using GohanMod.GohanCode.Events;
using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;

namespace GohanMod.GohanCode.Acts;

[HarmonyPatch(typeof(RunManager), nameof(RunManager.EnterNextAct))]
internal static class GohanBossRushGatePatch
{
    // 私有方法，游戏改名时只少清一次界面，不能让类型初始化失败拖垮每次换幕。
    private static readonly MethodInfo? ClearScreens = AccessTools.Method(typeof(RunManager), "ClearScreens");

    [HarmonyPrefix]
    private static bool Prefix(RunManager __instance, ref Task __result)
    {
        var state = __instance.DebugOnlyGetState();
        if (state is not { CurrentActIndex: GohanActFour.ActIndex - 1 } || state.Acts.Count <= GohanActFour.ActIndex
            || state.Acts[GohanActFour.ActIndex] is not GohanActFour)
        {
            return true;
        }

        __result = state.CurrentRoom is EventRoom { CanonicalEvent: GohanBossRushGate }
            ? Task.CompletedTask
            : EnterEvent(__instance, ModelDb.Event<GohanBossRushGate>());
        return false;
    }

    internal static async Task EnterEvent(RunManager run, EventModel model)
    {
        using var loading = new NetLoadingHandle(run.NetService);
        await run.FadeOut();
        ClearScreens?.Invoke(run, null);
        await run.EnterRoom(new EventRoom(model));
        await run.FadeIn();
    }
}

// 入口选完后事件已结束，原版会补一个「继续」按钮，点了会和延迟切幕抢跑；这里只清空不补。
[HarmonyPatch(typeof(NEventRoom), "SetOptions")]
internal static class GohanBossRushGateProceedPatch
{
    [HarmonyPrefix]
    private static bool Prefix(NEventRoom __instance, EventModel eventModel)
    {
        if (eventModel is not GohanBossRushGate { IsFinished: true })
        {
            return true;
        }

        __instance.Layout?.ClearOptions();
        return false;
    }
}
