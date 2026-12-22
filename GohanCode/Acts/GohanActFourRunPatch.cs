using GohanMod.GohanCode.Config;
using GohanMod.GohanCode.Growth;
using GohanMod.GohanCode.Monsters;
using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;

namespace GohanMod.GohanCode.Acts;

// RunManager.GenerateRooms 生成前三幕后尝试追加第四幕，地图与中途 Boss 由 GohanActFour 提供。
// GohanActFourBossPatches.cs 接管遭遇与战后奖励。Boss 数值、奖励和联机缩放在 GohanBalance 的第四幕段。
[HarmonyPatch(typeof(RunManager), nameof(RunManager.GenerateRooms))]
internal static class GohanActFourRunPatch
{
    [HarmonyPostfix]
    private static void AppendAct(RunManager __instance)
    {
        var state = __instance.DebugOnlyGetState();
        if (state is not { GameMode: GameMode.Standard, Acts.Count: GohanActFour.ActIndex }
            || GohanActFour.FriezaEncounter is not { } frieza)
        {
            return;
        }
#if STS2_BETA
        if (state.IsCustomGame)
        {
            return;
        }
#endif

        if (!ShouldAppend(state, __instance.IsSingleplayerOrFakeMultiplayer, GohanRunSettings.For(__instance)))
        {
            return;
        }

        // 第三幕保留原版 A10 双 Boss。第四幕只固定终点遭遇。
        var act = ModelDb.Act<GohanActFour>().ToMutable();
        act.SetBossEncounter(frieza);
        IReadOnlyList<ActModel> acts = [.. state.Acts, act];
        Traverse.Create(state).Property(nameof(RunState.Acts)).SetValue(acts);
    }

    // 设置读 GohanRunSettings：单人本地，联机以房主为准。
    private static bool ShouldAppend(RunState state, bool isSingleplayer, GohanRunSettings settings)
    {
        if (settings.DisableBossRush)
        {
            return false;
        }

        // 联动设置和让位逻辑是卡卡罗特同一版加的，读不到 LinkGohanBossRush 就是不兼容的老版
        var linkEnabled = settings.KakarotLinkBossRush;
        var hasKakarot = state.Players.Any(SaibamenElitePoolPatch.IsKakarot);

        // 老版卡卡罗特不会让出建筑师入口，它拦建筑师的局再追加第四幕就要打两次弗利萨
        if (linkEnabled == null
            && (hasKakarot || (isSingleplayer && KakarotSettings.Get("FriezaForAllCharacters") == true)))
        {
            return false;
        }

        if (state.Players.Any(GohanGrowth.IsGohan))
        {
            return true;
        }

        if (hasKakarot)
        {
            return linkEnabled == true;
        }

        return settings.AllowBossRushForAll;
    }
}
