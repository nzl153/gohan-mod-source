using GohanMod.GohanCode.Potential;
using GohanMod.GohanCode.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace GohanMod.GohanCode.Cards.Uncommon;

public class GohanMakeUpMind()
    : GohanCard(GohanBalance.MakeUpMindCost, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    protected override string ArtName => "gohan_make_up_mind";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CardsVar(GohanBalance.MakeUpMindDraw),
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        HoverTipFactory.FromPower<PotentialPower>(),
    ];

    protected override async Task OnPlayCard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<MakeUpMindPower>(
            choiceContext,
            Owner.Creature,
            DynamicVars.Cards.BaseValue,
            Owner.Creature,
            this);
    }

    protected override void OnUpgrade()
    {
        AddKeyword(CardKeyword.Innate);
    }
}
