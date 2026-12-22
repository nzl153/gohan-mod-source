using GohanMod.GohanCode.Potential;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;

namespace GohanMod.GohanCode.Cards.Token;

/// <summary>成年锻炼线的首回合开局牌。</summary>
public class GohanHandsOffPan() : GohanCard(GohanBalance.HandsOffPanCost, CardType.Skill, CardRarity.Token, TargetType.Self)
{
    protected override string ArtName => "gohan_hands_off_pan";
    protected override string PlaceholderArtName => "gohan_leave_my_dad_alone";

    protected override bool HasEnergyCostX => true;
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    public override bool CanBeGeneratedInCombat => false;
    public override bool CanBeGeneratedByModifiers => false;

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        HoverTipFactory.FromPower<PotentialPower>(),
    ];

    protected override async Task OnPlayCard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var amount = ResolveEnergyXValue();
        if (IsUpgraded)
        {
            amount += GohanBalance.HandsOffPanUpgradeBonus;
        }

        if (amount > 0)
        {
            await PotentialPower.AddAsync(choiceContext, Owner.Creature, amount, this);
        }
    }
}
