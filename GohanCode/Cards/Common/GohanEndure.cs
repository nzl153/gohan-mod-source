using GohanMod.GohanCode.Growth;
using GohanMod.GohanCode.Powers;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace GohanMod.GohanCode.Cards.Common;

public class GohanEndure()
    : GohanDualCard(GohanBalance.EndureCost, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    private const string TimidBlockKey = "TimidBlock";
    private const string AwakenedBlockKey = "AwakenedBlock";

    protected override string ArtName => "gohan_endure";
    public override bool GainsBlock => true;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CardsVar(GohanBalance.EndureTimidDraw),
        new GohanScalingVar(
            TimidBlockKey,
            GohanBalance.EndureTimidNextBlock,
            static card => GohanGrowth.GetStudyScalingBonus(card.Owner)),
        new GohanScalingBlockVar(
            AwakenedBlockKey,
            GohanBalance.EndureAwakenedBlock,
            ValueProp.Move,
            static card => GohanGrowth.GetTrainScalingBonus(card.Owner)),
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        HoverTipFactory.Static(StaticHoverTip.Block),
    ];

    protected override async Task OnPlayTimid(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, Owner);
        if (!Owner.Creature.IsAlive || !CombatManager.Instance.IsInProgress)
        {
            return;
        }

        var nextBlock = ((GohanScalingVar)DynamicVars[TimidBlockKey]).Calculate(this) + KnowledgeIsPowerPower.DelayedBonus(Owner.Creature);
        await PowerCmd.Apply<BlockNextTurnPower>(
            choiceContext,
            Owner.Creature,
            nextBlock,
            Owner.Creature,
            this);
    }

    protected override async Task OnPlayAwakened(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var blockVar = (GohanScalingBlockVar)DynamicVars[AwakenedBlockKey];
        await CreatureCmd.GainBlock(Owner.Creature, blockVar.Calculate(this), blockVar.Props, cardPlay);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Cards.UpgradeValueBy(GohanBalance.EndureTimidDrawUpgrade);
        DynamicVars[AwakenedBlockKey].UpgradeValueBy(GohanBalance.EndureAwakenedBlockUpgrade);
    }
}
