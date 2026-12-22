using GohanMod.GohanCode.Potential;
using GohanMod.GohanCode.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace GohanMod.GohanCode.Cards.Uncommon;

public class GohanGreatSaiyaman()
    : GohanCard(GohanBalance.GreatSaiyamanCost, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    private const string AmountKey = "Amount";

    protected override string ArtName => "gohan_great_saiyaman";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new PowerVar<GreatSaiyamanPower>(AmountKey, GohanBalance.GreatSaiyamanAmount),
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        HoverTipFactory.FromPower<PotentialPower>(),
        HoverTipFactory.Static(StaticHoverTip.Block),
    ];

    protected override async Task OnPlayCard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<GreatSaiyamanPower>(
            choiceContext,
            Owner.Creature,
            DynamicVars[AmountKey].BaseValue,
            Owner.Creature,
            this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars[AmountKey].UpgradeValueBy(GohanBalance.GreatSaiyamanUpgradeAmountBonus);
    }
}
