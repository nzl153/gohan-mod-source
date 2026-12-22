using BaseLib.Abstracts;
using BaseLib.Utils;
using Godot;
using GohanMod.GohanCode.Character;
using GohanMod.GohanCode.Future;
using GohanMod.GohanCode.Potential;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;

namespace GohanMod.GohanCode.Cards;

[Pool(typeof(GohanCardPool))]
public abstract class GohanCard(int cost, CardType type, CardRarity rarity, TargetType target)
    : CustomCardModel(cost, type, rarity, target)
{
    protected virtual string ArtName => null;

    /// <summary>资源包缺少专属卡图时使用的备用图名。</summary>
    protected virtual string PlaceholderArtName => null;

    public virtual GohanCardKind CardKind => GohanCardKind.Normal;

    /// <summary>
    /// 卡牌自身显式要求的最低潜力（如「放下包袱」= 1、「愤怒头击」= 10）；
    /// 觉醒牌 / 锻炼线双态牌的潜力门槛由 <see cref="GohanCardRules"/> 统一附加，无需子类重复声明。
    /// </summary>
    public virtual int ExplicitRequiredPotential => 0;

    protected virtual IEnumerable<IHoverTip> AdditionalHoverTips => Array.Empty<IHoverTip>();

    private protected void AddFutureDescriptionFlag(LocString description) =>
        description.Add("IsFuture", IsMutable && Owner != null && GohanFuture.IsActive(Owner.Creature) ? 1 : 0);

    private string FallbackPortrait => Type switch
    {
        CardType.Attack => ImageHelper.GetImagePath("packed/card_portraits/ironclad/strike_ironclad.png"),
        _ => ImageHelper.GetImagePath("packed/card_portraits/ironclad/defend_ironclad.png"),
    };

    public override string PortraitPath
    {
        get
        {
            if (ArtName != null)
            {
                var path = GohanAssets.CardPortrait(ArtName);
                if (ResourceLoader.Exists(path))
                {
                    return path;
                }
            }

            if (PlaceholderArtName != null)
            {
                var placeholderPath = GohanAssets.CardPortrait(PlaceholderArtName);
                if (ResourceLoader.Exists(placeholderPath))
                {
                    return placeholderPath;
                }
            }

            return FallbackPortrait;
        }
    }

    public override string CustomPortraitPath => PortraitPath;
    public override string BetaPortraitPath => PortraitPath;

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

            return GohanCardRules.CanPlayByRouteRules(this, Owner);
        }
    }

    protected override IEnumerable<IHoverTip> ExtraHoverTips
    {
        get
        {
            // 未来悟饭没有懦弱/觉醒，牌上的「潜力」实际读决意，悬停也换成决意的说明。
            var future = IsMutable && GohanFuture.IsActive(Owner?.Creature);
            var shown = new HashSet<string>();
            foreach (var tip in BaseHoverTips())
            {
                var resolved = future && tip is HoverTip { CanonicalModel: PotentialPower }
                    ? HoverTipFactory.FromPower<ResolvePower>()
                    : tip;
                if (resolved is not HoverTip h || shown.Add(h.Id))
                {
                    yield return resolved;
                }
            }
        }
    }

    private IEnumerable<IHoverTip> BaseHoverTips()
    {
        if (CardKind is GohanCardKind.Dual or GohanCardKind.Awakened || ExplicitRequiredPotential > 0)
        {
            yield return HoverTipFactory.FromPower<PotentialPower>();
        }

        foreach (var tip in AdditionalHoverTips)
        {
            yield return tip;
        }
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        // 复制类效果会重放 OnPlay，前一段可能已把潜力扣到门槛以下。
        if ((CardKind == GohanCardKind.Awakened || ExplicitRequiredPotential > 0)
            && !GohanCardRules.CanPlayByRouteRules(this, Owner))
        {
            return;
        }

        await OnPlayCard(choiceContext, cardPlay);

        if (CardKind == GohanCardKind.Awakened)
        {
            var wasAwakened = PotentialPower.IsAwakened(Owner.Creature);
            await GohanCardRules.SpendAwakenedPotentialCostAsync(choiceContext, this);
            if (wasAwakened && !PotentialPower.IsAwakened(Owner.Creature) && Owner.Creature.IsAlive && CombatManager.Instance.IsInProgress)
            {
                await OnFellBackToTimid(choiceContext);
            }
        }
    }

    protected virtual Task OnPlayCard(PlayerChoiceContext choiceContext, CardPlay cardPlay) => Task.CompletedTask;

    /// <summary>觉醒牌付完潜力后从觉醒退回懦弱时调用。</summary>
    protected virtual Task OnFellBackToTimid(PlayerChoiceContext choiceContext) => Task.CompletedTask;
}
