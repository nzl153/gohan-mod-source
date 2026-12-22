using GohanMod.GohanCode.Cards.Status;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace GohanMod.GohanCode.Cards.Common;

public class GohanShakingWithFear()
    : GohanCard(GohanBalance.ShakingWithFearCost, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    protected override string ArtName => "gohan_preview_lesson";
    public override bool GainsBlock => true;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CalculationBaseVar(GohanBalance.ShakingWithFearBlock),
        new CalculationExtraVar(GohanBalance.ShakingWithFearBlockPerFear),
        new CalculatedBlockVar(ValueProp.Move).WithMultiplier(
            static (card, _) => GohanFearHelper.CountFearInHand(card.Owner)),
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        HoverTipFactory.FromCard<GohanFear>(),
    ];

    protected override async Task OnPlayCard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var blockAmount = DynamicVars.CalculatedBlock.Calculate(null);
        await CreatureCmd.GainBlock(Owner.Creature, blockAmount, DynamicVars.CalculatedBlock.Props, cardPlay);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.CalculationBase.UpgradeValueBy(GohanBalance.ShakingWithFearUpgradeBlockBonus);
        DynamicVars.CalculationExtra.UpgradeValueBy(GohanBalance.ShakingWithFearUpgradeBlockPerFearBonus);
    }
}
