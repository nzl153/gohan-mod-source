using BaseLib.Abstracts;
using GohanMod.GohanCode.Forms;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace GohanMod.GohanCode.Powers;

/// <summary>
/// 赛亚超人装（中间态开局牌赋予）：+1 力量 +1 敏捷；单次受到超过 10 点伤害时退回原状并收回 1 力 1 敏。
/// </summary>
public sealed class SaiyamanSuitPower : CustomPowerModel
{
    private const string StrengthKey = "Strength";
    private const string DexterityKey = "Dexterity";
    private const string BreakDamageKey = "BreakDamage";

    private int _appliedStrength;
    private int _appliedDexterity;

    public override PowerInstanceType InstanceType => PowerInstanceType.None;
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;

    public override string CustomPackedIconPath =>
        GohanAssets.PowerIconOrFallback("saiyaman_suit", GohanAssets.PowerIcon("great_saiyaman"));

    public override string CustomBigIconPath =>
        GohanAssets.PowerBigIconOrFallback("saiyaman_suit", GohanAssets.PowerBigIcon("great_saiyaman"));

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar(StrengthKey, GohanBalance.SaiyamanSuitStrength),
        new DynamicVar(DexterityKey, GohanBalance.SaiyamanSuitDexterity),
        new DynamicVar(BreakDamageKey, GohanBalance.SaiyamanSuitBreakDamageThreshold),
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromPower<StrengthPower>(),
        HoverTipFactory.FromPower<DexterityPower>(),
    ];

    public override async Task BeforeApplied(Creature target, decimal amount, Creature applier, CardModel cardSource)
    {
        var ctx = new ThrowingPlayerChoiceContext();
        _appliedStrength = await GohanFormStats.ApplyOwnedBonusAsync<StrengthPower>(
            ctx,
            target,
            GohanBalance.SaiyamanSuitStrength,
            cardSource);
        _appliedDexterity = await GohanFormStats.ApplyOwnedBonusAsync<DexterityPower>(
            ctx,
            target,
            GohanBalance.SaiyamanSuitDexterity,
            cardSource);
    }

    public override async Task AfterDamageReceived(
        PlayerChoiceContext choiceContext,
        Creature target,
        DamageResult result,
        ValueProp props,
        Creature dealer,
        CardModel cardSource)
    {
        if (target != Owner
            || result.UnblockedDamage <= GohanBalance.SaiyamanSuitBreakDamageThreshold
            || !Owner.IsAlive
            || !CombatManager.Instance.IsInProgress)
        {
            return;
        }

        Flash();
        await PowerCmd.Remove(this);
    }

    public override async Task AfterRemoved(Creature oldOwner)
    {
        var str = _appliedStrength;
        var dex = _appliedDexterity;
        _appliedStrength = 0;
        _appliedDexterity = 0;

        await GohanFormStats.RollbackOwnedBonusAsync<StrengthPower>(oldOwner, str);
        await GohanFormStats.RollbackOwnedBonusAsync<DexterityPower>(oldOwner, dex);
    }
}
