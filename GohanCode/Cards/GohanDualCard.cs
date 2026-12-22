using GohanMod.GohanCode.Future;
using GohanMod.GohanCode.Potential;
using GohanMod.GohanCode.Powers;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;

namespace GohanMod.GohanCode.Cards;

/// <summary>两面牌效由子类实现。锁面与潜力扣费统一交给 GohanCardRules。</summary>
public abstract class GohanDualCard : GohanCard
{
    private const string DimOpenTag = "[color=#787878]";
    private const string DimCloseTag = "[/color]";

    private readonly TargetType _awakenedTarget;

    protected GohanDualCard(
        int cost,
        CardType type,
        CardRarity rarity,
        TargetType timidTarget,
        TargetType awakenedTarget)
        : base(cost, type, rarity, timidTarget)
    {
        _awakenedTarget = awakenedTarget;
    }

    protected GohanDualCard(int cost, CardType type, CardRarity rarity, TargetType sharedTarget)
        : this(cost, type, rarity, sharedTarget, sharedTarget)
    {
    }

    public override GohanCardKind CardKind => GohanCardKind.Dual;
    public TargetType TimidTargetType => base.TargetType;
    public TargetType AwakenedTargetType => _awakenedTarget;

    // 引擎在执行排队的出牌时会用当前 TargetType 重新校验目标；两面目标不同的牌若在排队期间切面会被取消，
    // 所以只要有一面要选敌人，两面都按 AnyEnemy 选，觉醒面的全体效果照常在 OnPlay 里打全体。
    public override TargetType TargetType =>
        TimidTargetType == AwakenedTargetType ? TimidTargetType
        : TimidTargetType == TargetType.AnyEnemy || AwakenedTargetType == TargetType.AnyEnemy ? TargetType.AnyEnemy
        : TimidTargetType;

    protected virtual GohanStance ResolveActiveStance(Creature owner) =>
        GohanCardRules.ResolveDualStance(Owner);

    protected virtual bool CanPlayInActiveStance(Creature owner, GohanStance activeStance) => true;

    // 觉醒面打出后消耗（永久成长类效果，照官方遗传算法/狂宴）。去向在 OnPlay 之前就定了，只能在这里改。
    protected virtual bool ExhaustsOnAwakenedPlay => false;

    protected override CardLocation GetResultLocationForCardPlay() =>
        ExhaustsOnAwakenedPlay && !IsDupe
            && (ResolveActiveStance(Owner.Creature) == GohanStance.Awakened
                || (!GohanFuture.IsActive(Owner.Creature) && Owner.Creature.HasPower<DoubleLifePower>()))
            ? new CardLocation(Owner, PileType.Exhaust, CardPilePosition.Bottom)
            : base.GetResultLocationForCardPlay();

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

            var owner = Owner.Creature;
            return CanPlayInActiveStance(owner, ResolveActiveStance(owner));
        }
    }

    /// <summary>「双面人生」补结懦弱面期间为 true，永久成长类效果据此只在觉醒面成长一次。</summary>
    protected bool IsResolvingBothFaces { get; private set; }

    /// <summary>正在结算的是哪一面（出牌结算期间才有值）；双面人生下和当前姿态不一定一致。</summary>
    internal GohanStance? ResolvingFace { get; private set; }

    private bool _awakenedResolvedThisPlay;

    private async Task PlayFace(GohanStance face, PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ResolvingFace = face;
        _awakenedResolvedThisPlay |= face == GohanStance.Awakened;
        try
        {
            await (face == GohanStance.Timid ? OnPlayTimid(choiceContext, cardPlay) : OnPlayAwakened(choiceContext, cardPlay));
        }
        finally
        {
            ResolvingFace = null;
        }
    }

    protected sealed override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.IsFirstInSeries)
        {
            _awakenedResolvedThisPlay = false;
        }

        await PlayFacesAsync(choiceContext, cardPlay);

        // 「怀旧」会在重放前把弃置改为回抽牌堆顶，重放切到觉醒面时仍要补消耗。
        if (ExhaustsOnAwakenedPlay && !IsDupe && _awakenedResolvedThisPlay && cardPlay.IsLastInSeries
            && cardPlay.ResultPile is PileType.Discard or PileType.Draw
            && Pile?.Type == PileType.Play
            && Owner.Creature.IsAlive && CombatManager.Instance.IsInProgress)
        {
            await CardCmd.Exhaust(choiceContext, this);
        }
    }

    private async Task PlayFacesAsync(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var owner = Owner.Creature;
        var awakened = ResolveActiveStance(owner) == GohanStance.Awakened;

        // 复制类效果会重放 OnPlay，前一段可能已把潜力扣到门槛以下（锻炼线 0 层就不能再出）
        if (!GohanCardRules.CanPlayByRouteRules(this, Owner))
        {
            return;
        }

        // 「双面人生」不看当前在哪一面：先结懦弱面再结觉醒面，潜力只在本来觉醒时扣
        if (!GohanFuture.IsActive(owner) && owner.GetPower<DoubleLifePower>() is { } doubleLife)
        {
            doubleLife.NotifyTriggered();
            IsResolvingBothFaces = true;
            await PlayFace(GohanStance.Timid, choiceContext, cardPlay);
            IsResolvingBothFaces = false;

            if (!owner.IsAlive || !CombatManager.Instance.IsInProgress)
            {
                return;
            }

            await PlayFace(GohanStance.Awakened, choiceContext, cardPlay);
            if (awakened)
            {
                await SpendAwakenedCostAndCheckFallBackAsync(choiceContext, owner);
            }
            return;
        }

        if (!awakened)
        {
            await PlayFace(GohanStance.Timid, choiceContext, cardPlay);
            return;
        }

        await PlayFace(GohanStance.Awakened, choiceContext, cardPlay);
        await SpendAwakenedCostAndCheckFallBackAsync(choiceContext, owner);
    }

    private async Task SpendAwakenedCostAndCheckFallBackAsync(PlayerChoiceContext choiceContext, Creature owner)
    {
        var wasAwakened = PotentialPower.IsAwakened(owner);
        await GohanCardRules.SpendAwakenedPotentialCostAsync(choiceContext, this, GohanStance.Awakened);
        if (wasAwakened && !PotentialPower.IsAwakened(owner) && owner.IsAlive && CombatManager.Instance.IsInProgress)
        {
            await OnFellBackToTimid(choiceContext);
        }
    }

    protected abstract Task OnPlayTimid(PlayerChoiceContext choiceContext, CardPlay cardPlay);

    protected abstract Task OnPlayAwakened(PlayerChoiceContext choiceContext, CardPlay cardPlay);

    protected override void AddExtraArgsToDescription(LocString description)
    {
        if (!IsMutable || Owner == null)
        {
            SetLineTags(description, string.Empty, string.Empty, string.Empty, string.Empty);
            return;
        }

        var inCombat = CombatManager.Instance.IsInProgress && CombatState != null;
        if (inCombat
            && Owner.Creature.HasPower<DoubleLifePower>()
            && !GohanFuture.IsActive(Owner.Creature))
        {
            SetLineTags(description, "[gold]", "[/gold]", "[gold]", "[/gold]");
            return;
        }

        if (GohanCardRules.TryGetLockedDualStance(Owner, out var lockedStance))
        {
            var activeOpen = inCombat ? "[gold]" : string.Empty;
            var activeClose = inCombat ? "[/gold]" : string.Empty;
            if (lockedStance == GohanStance.Awakened)
            {
                SetLineTags(description, DimOpenTag, DimCloseTag, activeOpen, activeClose);
            }
            else
            {
                SetLineTags(description, activeOpen, activeClose, DimOpenTag, DimCloseTag);
            }

            return;
        }

        if (!inCombat)
        {
            SetLineTags(description, string.Empty, string.Empty, string.Empty, string.Empty);
            return;
        }

        var isAwakened = ResolveActiveStance(Owner.Creature) == GohanStance.Awakened;
        SetLineTags(
            description,
            isAwakened ? string.Empty : "[gold]",
            isAwakened ? string.Empty : "[/gold]",
            isAwakened ? "[gold]" : string.Empty,
            isAwakened ? "[/gold]" : string.Empty);
    }

    private static void SetLineTags(
        LocString description,
        string timidOpen,
        string timidClose,
        string awakenedOpen,
        string awakenedClose)
    {
        description.Add("TimidOpen", timidOpen);
        description.Add("TimidClose", timidClose);
        description.Add("AwakenedOpen", awakenedOpen);
        description.Add("AwakenedClose", awakenedClose);
    }

    /// <summary>
    /// 供两面目标类型不同（如懦弱单体 / 觉醒全体）的双态牌在重放切换状态且无预设目标时，
    /// 确定性地选取一个存活可命中敌人；若原本指定目标已阵亡则不改打他人。
    /// </summary>
    protected Creature ResolveSingleEnemyTarget(Creature preferred)
    {
        if (preferred != null)
        {
            return preferred.IsAlive ? preferred : null;
        }

        var enemies = CombatState?.HittableEnemies.Where(e => e.IsAlive).ToList();
        if (enemies is not { Count: > 0 })
        {
            return null;
        }

        return enemies.Count == 1 ? enemies[0] : Owner.RunState.Rng.CombatTargets.NextItem(enemies);
    }
}
