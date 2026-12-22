using BaseLib.Utils;
using GohanMod.GohanCode.Potential;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace GohanMod.GohanCode.Cards.Common;

public class GohanDeepBreath() : GohanCard(GohanBalance.DeepBreathCost, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    private const string PotentialCostKey = "PotentialCost";

    protected override string ArtName => "gohan_deep_breath";

    public override int ExplicitRequiredPotential => DynamicVars[PotentialCostKey].IntValue;
    public override bool GainsBlock => true;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar(PotentialCostKey, GohanBalance.DeepBreathPotentialCost),
        new BlockVar(GohanBalance.DeepBreathBlock, ValueProp.Move),
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        HoverTipFactory.FromPower<PotentialPower>(),
    ];

    protected override async Task OnPlayCard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CommonActions.CardBlock(this, cardPlay);
        await PotentialPower.SpendAsync(choiceContext, Owner.Creature, DynamicVars[PotentialCostKey].IntValue, this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(GohanBalance.DeepBreathUpgradeBlockBonus);
    }
}
