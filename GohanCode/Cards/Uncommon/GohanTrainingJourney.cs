using GohanMod.GohanCode.Potential;
using GohanMod.GohanCode.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace GohanMod.GohanCode.Cards.Uncommon;

public class GohanTrainingJourney()
    : GohanCard(GohanBalance.TrainingJourneyCost, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    private const string PotentialKey = "Potential";

    protected override string ArtName => "gohan_training_journey";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new PowerVar<TrainingJourneyPower>(PotentialKey, GohanBalance.TrainingJourneyPotentialPerTurn),
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        HoverTipFactory.FromPower<PotentialPower>(),
    ];

    protected override async Task OnPlayCard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<TrainingJourneyPower>(
            choiceContext,
            Owner.Creature,
            DynamicVars[PotentialKey].BaseValue,
            Owner.Creature,
            this);
    }

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(GohanBalance.TrainingJourneyUpgradeCost - GohanBalance.TrainingJourneyCost);
    }
}
