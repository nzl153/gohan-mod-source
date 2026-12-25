using GohanMod.GohanCode.Powers;
using HarmonyLib;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;

namespace GohanMod.GohanCode.Patches;

/// <summary>
/// 卡牌上挂的能力悬浮框走非智能描述，原版不代入能力自己的变量，{Threshold} 之类会原样露出来；
/// 只给本 mod 的能力补上。
/// </summary>
[HarmonyPatch(typeof(PowerModel), "AddDumbVariablesToDescription")]
public static class GohanPowerHoverTipVarsPatch
{
    [HarmonyPostfix]
    public static void Postfix(PowerModel __instance, LocString description)
    {
        if (__instance.GetType().Namespace?.StartsWith("GohanMod") == true)
        {
            __instance.DynamicVars.AddTo(description);
            if (__instance is SpecialBeamCannonPower { IsMutable: true, Owner: not null } beam)
            {
                description.Add("DamageNow", beam.DamageBeforeVulnerable);
            }
        }
    }
}
