using GohanMod.GohanCode.Forms;
using GohanMod.GohanCode.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;

namespace GohanMod.GohanCode.Cards.Token;

/// <summary>成年均衡线的首回合开局牌。</summary>
public class GohanTransformSaiyaman()
    : GohanCard(GohanBalance.TransformSaiyamanCost, CardType.Power, CardRarity.Token, TargetType.Self)
{
    private const string StrengthKey = "Strength";
    private const string DexterityKey = "Dexterity";
    private const string BreakDamageKey = "BreakDamage";

    protected override string ArtName => "gohan_transform_saiyaman";
    protected override string PlaceholderArtName => "gohan_great_saiyaman";

    public override bool CanBeGeneratedInCombat => false;
    public override bool CanBeGeneratedByModifiers => false;

    protected override bool IsPlayable
    {
        get
        {
            if (!base.IsPlayable)
            {
                return false;
            }

            if (!IsMutable || CombatState == null)
            {
                return true;
            }

            return !GohanFormState.IsWearingSaiyamanSuit(Owner.Creature) && !GohanFormState.HasMajorTransform(Owner.Creature);
        }
    }

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar(StrengthKey, GohanBalance.SaiyamanSuitStrength),
        new DynamicVar(DexterityKey, GohanBalance.SaiyamanSuitDexterity),
        new DynamicVar(BreakDamageKey, GohanBalance.SaiyamanSuitBreakDamageThreshold),
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        HoverTipFactory.FromPower<StrengthPower>(),
        HoverTipFactory.FromPower<DexterityPower>(),
        HoverTipFactory.FromPower<SaiyamanSuitPower>(),
    ];

    protected override async Task OnPlayCard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (GohanFormState.IsWearingSaiyamanSuit(Owner.Creature) || GohanFormState.HasMajorTransform(Owner.Creature))
        {
            return;
        }

        await PowerCmd.Apply<SaiyamanSuitPower>(choiceContext, Owner.Creature, 1m, Owner.Creature, this);
    }

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(GohanBalance.TransformSaiyamanUpgradeCost - GohanBalance.TransformSaiyamanCost);
    }
}
