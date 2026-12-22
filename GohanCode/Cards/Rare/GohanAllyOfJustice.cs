using GohanMod.GohanCode.Potential;
using GohanMod.GohanCode.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace GohanMod.GohanCode.Cards.Rare;

public class GohanAllyOfJustice()
    : GohanCard(GohanBalance.AllyOfJusticeCost, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override string ArtName => "gohan_ally_of_justice";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CardsVar(GohanBalance.AllyOfJusticeDraw),
        new EnergyVar(GohanBalance.AllyOfJusticeEnergy),
        new DynamicVar("Limit", GohanBalance.AllyOfJusticePerTurnLimit),
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        HoverTipFactory.FromPower<PotentialPower>(),
        EnergyHoverTip,
    ];

    protected override async Task OnPlayCard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<AllyOfJusticePower>(choiceContext, Owner.Creature, 1m, Owner.Creature, this);
    }

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(GohanBalance.AllyOfJusticeUpgradeCost - GohanBalance.AllyOfJusticeCost);
    }
}
