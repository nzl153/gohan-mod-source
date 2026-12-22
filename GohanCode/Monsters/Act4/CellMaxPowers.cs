#nullable enable
using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace GohanMod.GohanCode.Monsters.Act4;

public sealed class CellMaxExposedPower : CustomPowerModel
{
    private const string DamageKey = "Damage";
    private const string ThresholdKey = "Threshold";

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override int DisplayAmount => Damage;
    public override string CustomPackedIconPath => GohanAssets.PowerIconOrFallback("cellmax_exposed", ModelDb.Power<VulnerablePower>().PackedIconPath);
    public override string CustomBigIconPath => GohanAssets.PowerBigIconOrFallback("cellmax_exposed", ModelDb.Power<VulnerablePower>().ResolvedBigIconPath);

    // Amount 恒 >= 1，避免 0 伤害时触发引擎的自动移除。
    public int Damage => Math.Max(0, Amount - 1);

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar(DamageKey, 0m),
        new DynamicVar(ThresholdKey, GohanBalance.CellMaxInterruptThreshold),
    ];

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay) =>
        target == Owner && props.IsPoweredAttack() ? GohanBalance.CellMaxExposedDamageMultiplier : 1m;

    public void SetProgress(int damage, int threshold)
    {
        AssertMutable();
        int capped = Math.Clamp(damage, 0, threshold);
        DynamicVars[DamageKey].BaseValue = capped;
        DynamicVars[ThresholdKey].BaseValue = threshold;
        SetAmount(capped + 1);
    }
}

/// <summary>沙鲁 Max 血量打空时不倒下，转入自爆流程（照原版瀑布巨人的 SteamEruptionPower）。</summary>
public sealed class CellMaxSelfDestructPower : CustomPowerModel
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string CustomPackedIconPath => GohanAssets.PowerIconOrFallback("cellmax_self_destruct", ModelDb.Power<VulnerablePower>().PackedIconPath);
    public override string CustomBigIconPath => GohanAssets.PowerBigIconOrFallback("cellmax_self_destruct", ModelDb.Power<VulnerablePower>().ResolvedBigIconPath);

#if STS2_BETA
    public override async Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature, CardModel? source, bool wasRemovalPrevented, float deathAnimLength)
#else
    public override async Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature, bool wasRemovalPrevented, float deathAnimLength)
#endif
    {
        if (!wasRemovalPrevented && creature == Owner && Owner.Monster is CellMax cell)
        {
            await cell.TriggerAboutToBlow();
        }
    }

    public override bool ShouldStopCombatFromEnding() => true;

    public override bool ShouldCreatureBeRemovedFromCombatAfterDeath(Creature creature) => creature != Owner;

    public override bool ShouldPowerBeRemovedAfterOwnerDeath() => false;
}
