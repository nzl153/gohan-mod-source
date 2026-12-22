using GohanMod.GohanCode.Cards.Status;
using GohanMod.GohanCode.Cards.Token;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;

namespace GohanMod.GohanCode.Cards.Rare;

public class GohanFaceYourFear()
    : GohanCard(GohanBalance.FaceYourFearCost, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    protected override string ArtName => "gohan_face_your_fear";

    protected override bool ShouldGlowGoldInternal => GohanFearHelper.CountFearInCombatPiles(Owner) > 0;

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
        await GohanFearHelper.TransformAllFearInCombatPilesToCourageAsync(choiceContext, Owner);
    }

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(GohanBalance.FaceYourFearUpgradeCost - GohanBalance.FaceYourFearCost);
    }
}
