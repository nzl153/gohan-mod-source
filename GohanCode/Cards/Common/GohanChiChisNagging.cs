using BaseLib.Utils;
using GohanMod.GohanCode.Potential;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace GohanMod.GohanCode.Cards.Common;

public class GohanChiChisNagging()
    : GohanCard(GohanBalance.ChiChisNaggingCost, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    private const string PotentialCostKey = "PotentialCost";

    protected override string ArtName => "gohan_chi_chis_nagging";
    public override bool GainsBlock => true;

    public override int ExplicitRequiredPotential => DynamicVars[PotentialCostKey].IntValue;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar(PotentialCostKey, GohanBalance.ChiChisNaggingPotentialCost),
        new BlockVar(GohanBalance.ChiChisNaggingBlock, ValueProp.Move),
        new CardsVar(GohanBalance.ChiChisNaggingDraw),
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        HoverTipFactory.FromPower<PotentialPower>(),
    ];

    protected override async Task OnPlayCard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PotentialPower.SpendAsync(choiceContext, Owner.Creature, DynamicVars[PotentialCostKey].IntValue, this);
        if (!Owner.Creature.IsAlive || !CombatManager.Instance.IsInProgress)
        {
            return;
        }

        await CommonActions.CardBlock(this, cardPlay);
        await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, Owner);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(GohanBalance.ChiChisNaggingUpgradeBlockBonus);
        DynamicVars.Cards.UpgradeValueBy(GohanBalance.ChiChisNaggingUpgradeDrawBonus);
    }
}
