#nullable enable
using BaseLib.Abstracts;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models.CardPools;

namespace GohanMod.GohanCode.Cards.Status;

public abstract class BuuSweet(string artName) : CustomCardModel(GohanBalance.BuuSweetCost, CardType.Status, CardRarity.Status, TargetType.Self)
{
    public override int MaxUpgradeLevel => 0;
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    public override bool CanBeGeneratedInCombat => false;
    public override bool CanBeGeneratedByModifiers => false;

    public override string PortraitPath => GohanAssets.CardPortrait(artName);
    public override string CustomPortraitPath => PortraitPath;
    public override string BetaPortraitPath => PortraitPath;
}

[Pool(typeof(StatusCardPool))]
public sealed class BuuCandy() : BuuSweet("gohan_buu_candy")
{
    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) => PlayerCmd.GainEnergy(GohanBalance.BuuCandyEnergy, Owner);
}

[Pool(typeof(StatusCardPool))]
public sealed class BuuChocolate() : BuuSweet("gohan_buu_chocolate")
{
    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) => CardPileCmd.Draw(choiceContext, GohanBalance.BuuChocolateDraw, Owner);
}
