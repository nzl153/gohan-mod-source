using BaseLib.Abstracts;
using GohanMod.GohanCode.Potential;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace GohanMod.GohanCode.Powers;

/// <summary>每次失去生命均会触发，与追踪器的回合首次掉血奖励叠加。</summary>
public sealed class EnragedPotentialPower : CustomPowerModel
{
    public override PowerInstanceType InstanceType => PowerInstanceType.None;
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override string CustomPackedIconPath => GohanAssets.PowerIcon("enraged_potential");
    public override string CustomBigIconPath => GohanAssets.PowerBigIcon("enraged_potential");

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromPower<PotentialPower>(),
    ];

    public override async Task AfterDamageReceived(
        PlayerChoiceContext choiceContext,
        Creature target,
        DamageResult result,
        ValueProp props,
        Creature dealer,
        CardModel cardSource)
    {
        if (target != Owner
            || result.UnblockedDamage <= 0
            || !Owner.IsAlive
            || !CombatManager.Instance.IsInProgress)
        {
            return;
        }

        Flash();
        await PotentialPower.AddAsync(choiceContext, Owner, Amount, null);
    }
}
