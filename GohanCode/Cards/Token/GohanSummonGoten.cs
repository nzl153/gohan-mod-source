using GohanMod.GohanCode.Forms;
using GohanMod.GohanCode.Pets;
using GohanMod.GohanCode.Powers;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace GohanMod.GohanCode.Cards.Token;

/// <summary>成年学识线的首回合开局牌，悟天阵亡后本场无法再次召唤。</summary>
public class GohanSummonGoten() : GohanCard(GohanBalance.SummonGotenCost, CardType.Skill, CardRarity.Token, TargetType.Self)
{
    private const string BaseHpKey = "BaseHp";
    private const string CalculatedHpKey = "CalculatedHp";
    private const string SuperSaiyanStudyKey = "SuperSaiyanStudy";

    protected override string ArtName => "gohan_summon_goten";
    protected override string PlaceholderArtName => "gohan_son_of_goku";

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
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

            return !GohanFormState.IsGotenPresent(Owner.Creature)
                && !GohanFormState.HasGotenDiedThisCombat(Owner.Creature);
        }
    }

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar(BaseHpKey, GohanBalance.GotenBaseHp),
        new CalculationBaseVar(0m),
        new CalculationExtraVar(1m),
        new CalculatedVar(CalculatedHpKey).WithMultiplier(
            static (card, _) => GotenSummonHelper.CalculateGotenHp(card.Owner)),
        new DynamicVar(SuperSaiyanStudyKey, GohanBalance.GotenSuperSaiyanStudyThreshold),
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        HoverTipFactory.FromPower<GotenGuardPower>(),
        HoverTipFactory.FromCard<GohanGotenAttack>(),
        HoverTipFactory.FromPower<GohanRagePower>(),
    ];

    protected override async Task OnPlayCard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await GotenSummonHelper.SummonAsync(choiceContext, Owner, this);
    }

    protected override void OnUpgrade()
    {
        AddKeyword(CardKeyword.Retain);
    }
}
