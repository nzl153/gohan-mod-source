using GohanMod.GohanCode.Presentation;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace GohanMod.GohanCode.Patches;

/// <summary>战斗里悟饭的生物节点就绪、死亡、复活时挂表现节点并刷新立绘。</summary>
[HarmonyPatch]
public static class GohanCombatVisualPatch
{
    [HarmonyPatch(typeof(NCreature), "_Ready")]
    [HarmonyPostfix]
    public static void ReadyPostfix(NCreature __instance) => GohanCombatPresentation.Attach(__instance?.Entity);

    [HarmonyPatch(typeof(NCreature), "StartDeathAnim")]
    [HarmonyPostfix]
    public static void DeathPostfix(NCreature __instance) => GohanCombatPresentation.Attach(__instance?.Entity);

    [HarmonyPatch(typeof(NCreature), "StartReviveAnim")]
    [HarmonyPostfix]
    public static void RevivePostfix(NCreature __instance) => GohanCombatPresentation.Attach(__instance?.Entity);
}
