using MegaCrit.Sts2.Core.Localization;
using GohanMod.GohanCode.Future;
using GohanMod.GohanCode.Potential;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace GohanMod.GohanCode.Cards.Rare;

/// <summary>通过潜力层数跨过门槛来切换状态，让追踪器同步形态并派发切换通知。</summary>
public class GohanGreatSaiyamanArrives() : GohanCard(GohanBalance.GreatSaiyamanArrivesCost, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    protected override void AddExtraArgsToDescription(LocString description)
    {
        AddFutureDescriptionFlag(description);
    }

    protected override string ArtName => "gohan_great_saiyaman_arrives";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CardsVar(GohanBalance.GreatSaiyamanArrivesDraw),
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        HoverTipFactory.FromPower<PotentialPower>(),
    ];

    protected override async Task OnPlayCard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        // 未来悟饭没有懦弱/觉醒状态，仅保留抽牌。
        if (!GohanFuture.IsActive(Owner.Creature))
        {
            var current = PotentialPower.Get(Owner.Creature);
            var threshold = GohanBalance.AwakenThreshold;
            if (current < threshold)
            {
                await PotentialPower.AddAsync(choiceContext, Owner.Creature, threshold - current, this);
            }
            else
            {
                await PotentialPower.SpendAsync(choiceContext, Owner.Creature, current - (threshold - 1), this);
            }
        }

        if (!Owner.Creature.IsAlive || !CombatManager.Instance.IsInProgress)
        {
            return;
        }

        await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, Owner);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Cards.UpgradeValueBy(GohanBalance.GreatSaiyamanArrivesUpgradeDrawBonus);
    }
}
