#nullable enable
using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Ascension;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;

namespace GohanMod.GohanCode.Monsters;

public sealed class BrotherhoodPower : CustomPowerModel
{
    private const string StrengthKey = "Strength";

    private static int StrengthGain => AscensionHelper.GetValueIfAscension(
        AscensionLevel.DeadlyEnemies, GohanBalance.CellJrBrotherhoodStrengthAscension, GohanBalance.CellJrBrotherhoodStrength);

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;
    public override string CustomPackedIconPath => GohanAssets.PowerIconOrFallback("cell_jr_brotherhood", ModelDb.Power<StrengthPower>().PackedIconPath);
    public override string CustomBigIconPath => GohanAssets.PowerBigIconOrFallback("cell_jr_brotherhood", ModelDb.Power<StrengthPower>().ResolvedBigIconPath);

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar(StrengthKey, GohanBalance.CellJrBrotherhoodStrength),
    ];

    public override LocString Description
    {
        get
        {
            var loc = base.Description;
            loc.Add(StrengthKey, StrengthGain);
            return loc;
        }
    }

    public override Task BeforeApplied(Creature target, decimal amount, Creature? applier, CardModel? cardSource)
    {
        // 施加前按当前进阶同步实际值，图标出现时悬停就是正确数字。
        DynamicVars[StrengthKey].BaseValue = StrengthGain;
        return Task.CompletedTask;
    }

    public override Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature,
#if STS2_V113
        CardModel? source,
#endif
        bool wasRemovalPrevented, float deathAnimLength)
    {
        if (wasRemovalPrevented || creature.Monster is not CellJr || creature.Side != Owner.Side || creature == Owner || !Owner.IsAlive)
        {
            return Task.CompletedTask;
        }

        EnemyPresenter.CellJrEnraged(Owner);
        return PowerCmd.Apply<StrengthPower>(choiceContext, Owner, StrengthGain, Owner, null);
    }
}
