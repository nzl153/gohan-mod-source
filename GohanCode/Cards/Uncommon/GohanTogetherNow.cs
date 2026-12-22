using GohanMod.GohanCode.Powers;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace GohanMod.GohanCode.Cards.Uncommon;

public class GohanTogetherNow()
    : GohanCard(GohanBalance.TogetherNowCost, CardType.Skill, CardRarity.Uncommon, TargetType.AnyAlly)
{
    protected override string ArtName => "gohan_together_now";
    public override CardMultiplayerConstraint MultiplayerConstraint => CardMultiplayerConstraint.MultiplayerOnly;
    public override bool GainsBlock => true;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new BlockVar(GohanBalance.TogetherNowBlock, ValueProp.Move),
        new PowerVar<StrengthPower>(GohanBalance.TogetherNowTempStrength),
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        HoverTipFactory.FromPower<StrengthPower>(),
    ];

    protected override async Task OnPlayCard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var ally = cardPlay.Target;
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, cardPlay);
        if (ally is { IsAlive: true } && CombatManager.Instance.IsInProgress)
        {
            await CreatureCmd.GainBlock(ally, DynamicVars.Block, cardPlay);
        }

        var strengthGain = DynamicVars.Strength.BaseValue;
        if (Owner.Creature.IsAlive && CombatManager.Instance.IsInProgress)
        {
            await PowerCmd.Apply<GohanTemporaryStrengthPower>(
                choiceContext,
                Owner.Creature,
                strengthGain,
                Owner.Creature,
                this);
        }

        if (ally is { IsAlive: true } && CombatManager.Instance.IsInProgress)
        {
            await PowerCmd.Apply<GohanTemporaryStrengthPower>(
                choiceContext,
                ally,
                strengthGain,
                Owner.Creature,
                this);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(GohanBalance.TogetherNowUpgradeBlockBonus);
        DynamicVars.Strength.UpgradeValueBy(GohanBalance.TogetherNowUpgradeTempStrengthBonus);
    }
}
