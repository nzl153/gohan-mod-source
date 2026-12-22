using GohanMod.GohanCode.Cards.Token;
using GohanMod.GohanCode.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace GohanMod.GohanCode.Cards.Rare;

public class GohanFaceWithin()
    : GohanCard(GohanBalance.FaceWithinCost, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override string ArtName => "gohan_face_within";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CardsVar(GohanBalance.FaceWithinDrawPerCourage),
        new BlockVar(GohanBalance.FaceWithinBlockPerCourage, ValueProp.Unpowered),
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        HoverTipFactory.FromCard<GohanCourage>(),
        HoverTipFactory.Static(StaticHoverTip.Block),
    ];

    protected override async Task OnPlayCard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<FaceWithinPower>(choiceContext, Owner.Creature, 1m, Owner.Creature, this);
    }

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(GohanBalance.FaceWithinUpgradeCost - GohanBalance.FaceWithinCost);
    }
}
