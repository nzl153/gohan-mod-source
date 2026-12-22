#nullable enable
using HarmonyLib;
using MegaCrit.Sts2.Core.Models;

namespace GohanMod.GohanCode.Acts;

[HarmonyPatch(typeof(EncounterModel), nameof(EncounterModel.BossNodePath), MethodType.Getter)]
internal static class GohanFriezaMapIconPatch
{
    [HarmonyPostfix]
    private static void Postfix(EncounterModel __instance, ref string __result)
    {
        if (__instance.Id.Entry == "KAKAROTMOD-FRIEZA_BOSS_ENCOUNTER")
        {
            __result = GohanActFour.FriezaIconPath;
        }
    }
}
