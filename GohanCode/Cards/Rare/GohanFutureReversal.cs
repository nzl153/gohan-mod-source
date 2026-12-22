using MegaCrit.Sts2.Core.ValueProps;
using GohanMod.GohanCode.Potential;
using GohanMod.GohanCode.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace GohanMod.GohanCode.Cards.Rare;

public class GohanFutureReversal()
    : GohanCard(GohanBalance.FutureReversalCost, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    private const string BlockKey = "ReversalBlock";

    protected override string ArtName => "gohan_future_reversal";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new BlockVar(BlockKey, GohanBalance.FutureReversalBlock, ValueProp.Unpowered),
        new CardsVar(GohanBalance.FutureReversalDraw),
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        HoverTipFactory.FromPower<PotentialPower>(),
    ];

    protected override async Task OnPlayCard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<FutureReversalPower>(
            choiceContext,
            Owner.Creature,
            DynamicVars[BlockKey].BaseValue,
            Owner.Creature,
            this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars[BlockKey].UpgradeValueBy(GohanBalance.FutureReversalUpgradeBlockBonus);
    }
}
