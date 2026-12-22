using GohanMod.GohanCode.Cards;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;

namespace GohanMod.GohanCode.Future.Cards;

/// <summary>决意达到超一门槛时由阶段 Power 发放。</summary>
public class GohanFutureAwakening() : GohanCard(GohanBalance.FutureAwakeningCost, CardType.Skill, CardRarity.Ancient, TargetType.Self)
{
    private const string StrengthKey = "Strength";
    private const string DexterityKey = "Dexterity";

    protected override string ArtName => "gohan_future_awakening";
    protected override string PlaceholderArtName => "gohan_never_forgive";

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

            return GohanFuture.GetStage(Owner.Creature) == GohanFutureStage.Base;
        }
    }

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar(StrengthKey, GohanBalance.FutureSuperSaiyanStrength),
        new DynamicVar(DexterityKey, GohanBalance.FutureSuperSaiyanDexterity),
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        HoverTipFactory.FromPower<StrengthPower>(),
        HoverTipFactory.FromPower<DexterityPower>(),
        HoverTipFactory.FromPower<GohanFutureSuperSaiyanPower>(),
        HoverTipFactory.FromPower<ResolvePower>(),
    ];

    protected override async Task OnPlayCard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (GohanFuture.GetStage(Owner.Creature) != GohanFutureStage.Base)
        {
            return;
        }

        await GohanFuture.TransitionToSuperSaiyanAsync(Owner.Creature);
    }

    protected override void OnUpgrade()
    {
        AddKeyword(CardKeyword.Retain);
    }
}
