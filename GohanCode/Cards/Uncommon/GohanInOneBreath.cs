using GohanMod.GohanCode.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace GohanMod.GohanCode.Cards.Uncommon;

public class GohanInOneBreath()
    : GohanCard(GohanBalance.InOneBreathCost, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    private const string CardPlayKey = "CardPlay";

    protected override string ArtName => "gohan_in_one_breath";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar(CardPlayKey, GohanBalance.InOneBreathCardThreshold),
        new CardsVar(GohanBalance.InOneBreathDraw),
    ];

    protected override async Task OnPlayCard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<InOneBreathPower>(
            choiceContext,
            Owner.Creature,
            DynamicVars.Cards.BaseValue,
            Owner.Creature,
            this);
    }

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(GohanBalance.InOneBreathUpgradeCost - GohanBalance.InOneBreathCost);
    }
}
