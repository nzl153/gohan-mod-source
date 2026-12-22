using BaseLib.Abstracts;
using GohanMod.GohanCode.Cards;
using GohanMod.GohanCode.Growth;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace GohanMod.GohanCode.Powers;

public sealed class KnowledgeIsPowerPower : CustomPowerModel
{
    public override PowerInstanceType InstanceType => PowerInstanceType.None;
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override string CustomPackedIconPath => GohanAssets.PowerIcon("knowledge_is_power");
    public override string CustomBigIconPath => GohanAssets.PowerBigIcon("knowledge_is_power");

    public override decimal ModifyDamageAdditive(
        Creature target,
        decimal amount,
        ValueProp props,
        Creature dealer,
        CardModel cardSource,
        CardPlay cardPlay)
    {
        if (dealer != Owner || !props.IsPoweredAttack() || !MatchesCard(cardSource))
        {
            return 0m;
        }

        return (GohanGrowth.GetStudy(Owner.Player) / GohanBalance.KnowledgeIsPowerStudyDivisor) * Amount;
    }

    public override decimal ModifyBlockAdditive(
        Creature target,
        decimal block,
        ValueProp props,
        CardModel cardSource,
        CardPlay cardPlay)
    {
        if (target != Owner || !props.IsPoweredCardOrMonsterMoveBlock() || !MatchesCard(cardSource))
        {
            return 0m;
        }

        return (GohanGrowth.GetStudy(Owner.Player) / GohanBalance.KnowledgeIsPowerStudyDivisor) * Amount;
    }

    private bool MatchesCard(CardModel cardSource)
    {
        if (cardSource is not GohanCard gohanCard || gohanCard.Owner?.Creature != Owner)
        {
            return false;
        }

        return GohanCardRules.IsTimidCardOrFace(gohanCard, includeDoubleLife: false);
    }

    // 延迟结算的懦弱面（硬扛）格挡存进能力里，结算时已没有卡牌来源，打出时就把加成算进去。
    internal static int DelayedBonus(Creature owner) =>
        owner?.GetPower<KnowledgeIsPowerPower>() is { } power
            ? GohanGrowth.GetStudy(owner.Player) / GohanBalance.KnowledgeIsPowerStudyDivisor * power.Amount
            : 0;
}
