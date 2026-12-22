using MegaCrit.Sts2.Core.Localization;
using GohanMod.GohanCode.Future;
using GohanMod.GohanCode.Potential;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace GohanMod.GohanCode.Cards.Uncommon;

public class GohanChangeOfHeart()
    : GohanCard(GohanBalance.ChangeOfHeartCost, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override void AddExtraArgsToDescription(LocString description)
    {
        AddFutureDescriptionFlag(description);
    }

    private const string PotentialKey = "Potential";

    protected override string ArtName => "gohan_change_of_heart";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar(PotentialKey, GohanBalance.ChangeOfHeartPotentialDelta),
        new CardsVar(GohanBalance.ChangeOfHeartDraw),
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
            var delta = DynamicVars[PotentialKey].IntValue;
            if (PotentialPower.IsAwakened(Owner.Creature))
            {
                await PotentialPower.SpendAsync(choiceContext, Owner.Creature, delta, this);
            }
            else
            {
                await PotentialPower.AddAsync(choiceContext, Owner.Creature, delta, this);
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
        DynamicVars.Cards.UpgradeValueBy(GohanBalance.ChangeOfHeartUpgradeDrawBonus);
    }
}
