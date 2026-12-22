using GohanMod.GohanCode.Config;
using GohanMod.GohanCode.Growth;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;

namespace GohanMod.GohanCode.Monsters;

/// <summary>
/// 龙珠精英默认只在队里有悟饭或卡卡罗特时进精英池。
/// 卡卡罗特只认角色 ID，不引用它的程序集，没装也不影响；卡卡罗特可以用它的「允许出现悟饭的精英怪」关掉。
/// 设置读 GohanRunSettings（单人本地，联机以房主为准）。
/// </summary>
[HarmonyPatch]
public static class SaibamenElitePoolPatch
{
    private const string KakarotCharacterId = "KAKAROTMOD-KAKAROT";

    private static bool _filterAll;
    private static bool _filterSaibamen;
    private static bool _filterCellJr;
    private static bool _filterDabura;

    public static bool IsKakarot(Player player) => player?.Character?.Id.Entry == KakarotCharacterId;

    // 两个分支都有的入口：正式版 ActModel 没有 GenerateRooms(RunState) 重载。
    [HarmonyPatch(typeof(RunManager), nameof(RunManager.GenerateRooms))]
    [HarmonyPrefix]
    private static void BeforeGenerate(RunManager __instance)
    {
        var state = Traverse.Create(__instance).Property("State").GetValue<RunState>();
        if (state == null)
        {
            return;
        }

        var settings = GohanRunSettings.For(__instance);
        // 老版卡卡罗特读不到这个设置，按打开处理，和以前一样。
        bool kakarotLinked = settings.KakarotLinkElites != false;
        bool hasLinkedCharacter = state.Players.Any(p => GohanGrowth.IsGohan(p) || (kakarotLinked && IsKakarot(p)));
        _filterAll = settings.DisableAllElites || (!settings.AllowSaibamenForAll && !hasLinkedCharacter);
        _filterSaibamen = settings.DisableSaibamen;
        _filterCellJr = settings.DisableCellJr;
        _filterDabura = settings.DisableDabura;
    }

    [HarmonyPatch(typeof(RunManager), nameof(RunManager.GenerateRooms))]
    [HarmonyFinalizer]
    private static void AfterGenerate()
    {
        _filterAll = _filterSaibamen = _filterCellJr = _filterDabura = false;
    }

    [HarmonyPatch(typeof(ActModel), nameof(ActModel.AllEliteEncounters), MethodType.Getter)]
    [HarmonyPostfix]
    private static void FilterElites(ref IEnumerable<EncounterModel> __result)
    {
        if (_filterAll || _filterSaibamen || _filterCellJr || _filterDabura)
        {
            __result = __result.Where(static e => !Filtered(e)).ToList();
        }
    }

    private static bool Filtered(EncounterModel e) => e switch
    {
        SaibamenElite => _filterAll || _filterSaibamen,
        CellJrElite => _filterAll || _filterCellJr,
        DaburaElite => _filterAll || _filterDabura,
        _ => false,
    };
}
