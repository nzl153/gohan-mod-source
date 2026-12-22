using GohanMod.GohanCode.Potential;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace GohanMod.GohanCode.Potions;

/// <summary>老界王神的祝福：获得潜力（未来悟饭时转成决意）。</summary>
public sealed class OldKaiBlessing : GohanPotion
{
    public override PotionRarity Rarity => PotionRarity.Uncommon;
    public override PotionUsage Usage => PotionUsage.CombatOnly;
    public override TargetType TargetType => TargetType.Self;
    protected override string ArtName => "potion_old_kai";

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Potential", GohanBalance.OldKaiBlessingPotential)];
    public override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<PotentialPower>()];

    protected override Task OnUse(PlayerChoiceContext choiceContext, Creature target) =>
        PotentialPower.AddAsync(choiceContext, Owner.Creature, DynamicVars["Potential"].IntValue, null);
}
