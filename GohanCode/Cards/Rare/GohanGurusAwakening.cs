using GohanMod.GohanCode.Potential;
using GohanMod.GohanCode.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace GohanMod.GohanCode.Cards.Rare;

public class GohanGurusAwakening()
    : GohanCard(GohanBalance.GurusAwakeningCost, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    private const string PotentialKey = "Potential";

    protected override string ArtName => "gohan_gurus_awakening";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new PowerVar<PotentialPower>(PotentialKey, GohanBalance.GurusAwakeningPotentialPerTurn),
        new CardsVar(GohanBalance.GurusAwakeningDrawPerTurn),
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        HoverTipFactory.FromPower<PotentialPower>(),
    ];

    protected override async Task OnPlayCard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<GurusAwakeningPower>(choiceContext, Owner.Creature, 1m, Owner.Creature, this);
    }

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(GohanBalance.GurusAwakeningUpgradeCost - GohanBalance.GurusAwakeningCost);
    }
}
