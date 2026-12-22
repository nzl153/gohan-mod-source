using GohanMod.GohanCode.Growth;
using GohanMod.GohanCode.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace GohanMod.GohanCode.Cards.Uncommon;

public class GohanWildernessSurvival()
    : GohanCard(GohanBalance.WildernessSurvivalCost, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    private const string CalculatedBlockKey = "CalculatedBlock";

    protected override string ArtName => "gohan_wilderness_survival";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CalculationBaseVar(GohanBalance.WildernessSurvivalBlock),
        new CalculationExtraVar(GohanBalance.WildernessSurvivalBlockPerTrainBonus),
        new CalculatedVar(CalculatedBlockKey).WithMultiplier(
            static (card, _) => GohanGrowth.GetTrainScalingBonus(card.Owner)),
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        HoverTipFactory.Static(StaticHoverTip.Block),
    ];

    protected override async Task OnPlayCard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var blockAmount = ((CalculatedVar)DynamicVars[CalculatedBlockKey]).Calculate(null);
        await PowerCmd.Apply<WildernessSurvivalPower>(
            choiceContext,
            Owner.Creature,
            blockAmount,
            Owner.Creature,
            this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.CalculationBase.UpgradeValueBy(GohanBalance.WildernessSurvivalUpgradeBlockBonus);
    }
}
