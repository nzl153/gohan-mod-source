using MegaCrit.Sts2.Core.Localization;
using GohanMod.GohanCode.Potential;
using GohanMod.GohanCode.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;

namespace GohanMod.GohanCode.Cards.Rare;

public class GohanDoubleLife()
    : GohanCard(GohanBalance.DoubleLifeCost, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    protected override void AddExtraArgsToDescription(LocString description)
    {
        AddFutureDescriptionFlag(description);
    }

    protected override string ArtName => "gohan_double_life";

    public override IEnumerable<CardKeyword> CanonicalKeywords =>
    [
        CardKeyword.Exhaust,
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        HoverTipFactory.FromPower<PotentialPower>(),
    ];

    protected override async Task OnPlayCard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<DoubleLifePower>(choiceContext, Owner.Creature, 1m, Owner.Creature, this);
    }

    protected override void OnUpgrade()
    {
        AddKeyword(CardKeyword.Retain);
    }
}
