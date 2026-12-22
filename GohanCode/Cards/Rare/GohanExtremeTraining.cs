using GohanMod.GohanCode.Potential;
using GohanMod.GohanCode.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace GohanMod.GohanCode.Cards.Rare;

public class GohanExtremeTraining()
    : GohanCard(GohanBalance.ExtremeTrainingCost, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    private const string PotentialLossKey = "PotentialLoss";

    protected override string ArtName => "gohan_extreme_training";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar(PotentialLossKey, GohanBalance.ExtremeTrainingEndTurnPotentialLoss),
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        HoverTipFactory.FromPower<PotentialPower>(),
    ];

    protected override async Task OnPlayCard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<ExtremeTrainingPower>(choiceContext, Owner.Creature, 1m, Owner.Creature, this);
    }

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(GohanBalance.ExtremeTrainingUpgradeCost - GohanBalance.ExtremeTrainingCost);
    }
}
