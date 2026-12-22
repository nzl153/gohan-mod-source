using GohanMod.GohanCode.Cards;
using GohanMod.GohanCode.Cards.Status;
using GohanMod.GohanCode.Cards.Token;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;

namespace GohanMod.GohanCode.Potions;

public sealed class CalmTea : GohanPotion
{
    public override PotionRarity Rarity => PotionRarity.Common;
    public override PotionUsage Usage => PotionUsage.CombatOnly;
    public override TargetType TargetType => TargetType.Self;
    protected override string ArtName => "potion_calm_tea";

    public override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromCard<GohanFear>(),
        HoverTipFactory.FromCard<GohanCourage>(),
    ];

    protected override async Task OnUse(PlayerChoiceContext choiceContext, Creature target)
    {
        await GohanFearHelper.TransformFearInHandToCourageAsync(Owner);
    }
}
