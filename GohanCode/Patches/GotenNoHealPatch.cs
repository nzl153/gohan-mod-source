using GohanMod.GohanCode.Pets;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;

namespace GohanMod.GohanCode.Patches;

/// <summary>
/// 悟天设计规则：战斗中不能给悟天回血。
/// 引擎 <see cref="CreatureCmd.Heal"/> 无 ShouldHeal 钩子，因此在此拦截针对 <see cref="GotenPet"/> 的回血命令。
/// </summary>
[HarmonyPatch(typeof(CreatureCmd), nameof(CreatureCmd.Heal))]
internal static class GotenNoHealPatch
{
    [HarmonyPrefix]
    private static bool Prefix(Creature creature, ref Task __result)
    {
        if (creature?.Monster is GotenPet)
        {
            __result = Task.CompletedTask;
            return false;
        }

        return true;
    }
}
