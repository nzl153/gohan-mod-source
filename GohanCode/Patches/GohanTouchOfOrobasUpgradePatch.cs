using GohanMod.GohanCode.Relics;
using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;

namespace GohanMod.GohanCode.Patches;

/// <summary>
/// 让奥罗巴斯的「奥罗巴斯之触」能将悟饭初始遗物「四星球帽子」升级为「四星球」。
/// </summary>
[HarmonyPatch(typeof(TouchOfOrobas), nameof(TouchOfOrobas.GetUpgradedStarterRelic))]
public static class GohanTouchOfOrobasUpgradePatch
{
    [HarmonyPostfix]
    public static void Postfix(RelicModel starterRelic, ref RelicModel __result)
    {
        if (starterRelic.Id == ModelDb.Relic<FourStarHat>().Id)
        {
            __result = ModelDb.Relic<FourStarBall>();
        }
    }
}
