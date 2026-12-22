using GohanMod.GohanCode.Cards;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;

namespace GohanMod.GohanCode.Future.Cards;

/// <summary>未来超一时，决意达到最后希望门槛后由阶段 Power 发放。</summary>
public class GohanFutureLastHope() : GohanCard(GohanBalance.FutureLastHopeCost, CardType.Skill, CardRarity.Ancient, TargetType.Self)
{
    private const string StrengthKey = "Strength";
    private const string DexterityKey = "Dexterity";
    private const string VigorKey = "Vigor";

    protected override string ArtName => "gohan_future_last_hope";
    protected override string PlaceholderArtName => "gohan_father_son_kamehameha";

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

            return GohanFuture.IsActive(Owner.Creature)
                && GohanFuture.GetStage(Owner.Creature) != GohanFutureStage.LastHope;
        }
    }

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar(StrengthKey, GohanBalance.FutureLastHopeStrength),
        new DynamicVar(DexterityKey, GohanBalance.FutureLastHopeDexterity),
        new DynamicVar(VigorKey, GohanBalance.FutureLastHopeVigorPerTurn),
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        HoverTipFactory.FromPower<StrengthPower>(),
        HoverTipFactory.FromPower<DexterityPower>(),
        HoverTipFactory.FromPower<GohanFutureLastHopePower>(),
        HoverTipFactory.FromPower<VigorPower>(),
        HoverTipFactory.FromCard<GohanFutureHopeToYou>(),
    ];

    protected override async Task OnPlayCard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (!GohanFuture.IsActive(Owner.Creature)
            || GohanFuture.GetStage(Owner.Creature) == GohanFutureStage.LastHope)
        {
            return;
        }

        await GohanFuture.TransitionToLastHopeAsync(Owner.Creature);
    }

    protected override void OnUpgrade()
    {
        AddKeyword(CardKeyword.Retain);
    }
}
