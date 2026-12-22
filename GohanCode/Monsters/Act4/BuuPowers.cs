#nullable enable
using BaseLib.Abstracts;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;

namespace GohanMod.GohanCode.Monsters.Act4;

public abstract class BuuMechanicPower<TFallback>(string artName) : CustomPowerModel where TFallback : PowerModel
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;
    public override string CustomPackedIconPath => GohanAssets.PowerIconOrFallback(artName, ModelDb.Power<TFallback>().PackedIconPath);
    public override string CustomBigIconPath => GohanAssets.PowerBigIconOrFallback(artName, ModelDb.Power<TFallback>().ResolvedBigIconPath);
}

public abstract class BuuFormPower<TFallback>(string artName) : BuuMechanicPower<TFallback>(artName) where TFallback : PowerModel
{
    private const string AllyDeathStrengthKey = "AllyDeathStrength";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar(AllyDeathStrengthKey, GohanBalance.BuuAllyDeathStrength),
    ];

    public override LocString Description
    {
        get
        {
            var loc = base.Description;
            loc.Add(AllyDeathStrengthKey, MajinBuu.AllyDeathStrength);
            return loc;
        }
    }

    public override Task BeforeApplied(Creature target, decimal amount, Creature? applier, CardModel? cardSource)
    {
        DynamicVars[AllyDeathStrengthKey].BaseValue = MajinBuu.AllyDeathStrength;
        return Task.CompletedTask;
    }
}

public sealed class BuuCandyPower() : BuuFormPower<EnergyNextTurnPower>("buu_candy")
{
    public override bool ShouldOwnerDeathTriggerFatal() => false;
}

public sealed class BuuChocolatePower() : BuuFormPower<WellLaidPlansPower>("buu_chocolate");
public sealed class BuuAbsorbPower() : BuuMechanicPower<StrengthPower>("buu_absorb");

[HarmonyPatch(typeof(PowerModel), nameof(PowerModel.GetScaledAmountForMultiplayer))]
internal static class BuuRegenScalingPatch
{
    private static bool Prefix(PowerModel __instance, decimal amount, Creature? applier, Creature target, ref decimal __result)
    {
        if (__instance is not RegenPower || applier != target || target.Monster is not MajinBuu)
        {
            return true;
        }

        __result = amount;
        return false;
    }
}
