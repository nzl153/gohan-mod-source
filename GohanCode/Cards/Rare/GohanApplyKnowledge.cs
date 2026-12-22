using GohanMod.GohanCode.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace GohanMod.GohanCode.Cards.Rare;

public class GohanApplyKnowledge()
    : GohanCard(GohanBalance.ApplyKnowledgeCost, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    private const string BlockAmountKey = "BlockAmount";

    protected override string ArtName => "gohan_apply_knowledge";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new PowerVar<ApplyKnowledgePower>(BlockAmountKey, GohanBalance.ApplyKnowledgeBlock),
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        HoverTipFactory.Static(StaticHoverTip.Block),
    ];

    protected override async Task OnPlayCard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<ApplyKnowledgePower>(
            choiceContext,
            Owner.Creature,
            DynamicVars[BlockAmountKey].BaseValue,
            Owner.Creature,
            this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars[BlockAmountKey].UpgradeValueBy(GohanBalance.ApplyKnowledgeUpgradeBlockBonus);
    }
}
