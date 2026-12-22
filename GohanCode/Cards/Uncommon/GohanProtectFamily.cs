using GohanMod.GohanCode.Cards.Status;
using GohanMod.GohanCode.Cards.Token;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;

namespace GohanMod.GohanCode.Cards.Uncommon;

public class GohanProtectFamily()
    : GohanCard(GohanBalance.ProtectFamilyCost, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override string ArtName => "gohan_protect_family";

    protected override bool ShouldGlowGoldInternal => GohanFearHelper.CountFearInHand(Owner) > 0;

    public override IEnumerable<CardKeyword> CanonicalKeywords =>
    [
        CardKeyword.Exhaust,
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        HoverTipFactory.FromCard<GohanFear>(),
        HoverTipFactory.FromCard<GohanCourage>(),
    ];

    protected override async Task OnPlayCard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await GohanFearHelper.TransformFearInHandToCourageAsync(Owner);
    }

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(GohanBalance.ProtectFamilyUpgradeCost - GohanBalance.ProtectFamilyCost);
    }
}
