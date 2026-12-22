using BaseLib.Abstracts;
using GohanMod.GohanCode.Forms;
using GohanMod.GohanCode.Potential;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;

namespace GohanMod.GohanCode.Powers;

/// <summary>沙鲁期潜力爆发进入超二。锻炼线的觉醒超二由 PotentialTrackerPower 同步。</summary>
public sealed class CellSuperSaiyan2Power : CustomPowerModel
{
    private const string StrengthKey = "Strength";
    private const string DexterityKey = "Dexterity";

    private int _appliedStrength;
    private int _appliedDexterity;

    public override PowerInstanceType InstanceType => PowerInstanceType.None;
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;

    public override string CustomPackedIconPath =>
        GohanAssets.PowerIconOrFallback("cell_super_saiyan_2", ModelDb.Power<StrengthPower>().PackedIconPath);

    public override string CustomBigIconPath =>
        GohanAssets.PowerBigIconOrFallback("cell_super_saiyan_2", ModelDb.Power<StrengthPower>().ResolvedBigIconPath);

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar(StrengthKey, GohanBalance.CellSuperSaiyan2Strength),
        new DynamicVar(DexterityKey, GohanBalance.CellSuperSaiyan2Dexterity),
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
            GohanBalance.CellSuperSaiyan2Strength,
            cardSource);
        _appliedDexterity = await GohanFormStats.ApplyOwnedBonusAsync<DexterityPower>(
            ctx,
            target,
            GohanBalance.CellSuperSaiyan2Dexterity,
            cardSource);
    }

    public override Task AfterApplied(Creature applier, CardModel cardSource)
    {
        return Owner.GetPower<PotentialTrackerPower>()?.SyncAwakeningBonusAsync(new ThrowingPlayerChoiceContext())
            ?? Task.CompletedTask;
    }

    public override async Task AfterRemoved(Creature oldOwner)
    {
        var str = _appliedStrength;
        var dex = _appliedDexterity;
        _appliedStrength = 0;
        _appliedDexterity = 0;

        await GohanFormStats.RollbackOwnedBonusAsync<StrengthPower>(oldOwner, str);
        await GohanFormStats.RollbackOwnedBonusAsync<DexterityPower>(oldOwner, dex);

        if (oldOwner.IsAlive && CombatManager.Instance.IsInProgress)
        {
            if (oldOwner.GetPower<PotentialTrackerPower>() is { } tracker)
            {
                await tracker.SyncAwakeningBonusAsync(new ThrowingPlayerChoiceContext());
            }
        }
    }
}
