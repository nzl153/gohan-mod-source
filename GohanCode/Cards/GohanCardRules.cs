using GohanMod.GohanCode.Future;
using GohanMod.GohanCode.Growth;
using GohanMod.GohanCode.Potential;
using GohanMod.GohanCode.Powers;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

namespace GohanMod.GohanCode.Cards;

/// <summary>统一判断路线锁面、可打性、潜力扣费和战斗内费用。</summary>
public static class GohanCardRules
{
    public static bool TryGetLockedDualStance(Player owner, out GohanStance lockedStance)
    {
        if (GohanFuture.IsActive(owner?.Creature))
        {
            lockedStance = GohanStance.Awakened;
            return true;
        }

        switch (GohanGrowth.GetRoute(owner))
        {
            case GohanRoute.Scholar:
                lockedStance = GohanStance.Timid;
                return true;
            case GohanRoute.Fighter:
                lockedStance = GohanStance.Awakened;
                return true;
            default:
                lockedStance = GohanStance.Timid;
                return false;
        }
    }

    public static GohanStance ResolveDualStance(Player owner)
    {
        if (TryGetLockedDualStance(owner, out var locked))
        {
            return locked;
        }

        return PotentialPower.GetStance(owner?.Creature);
    }

    /// <summary>
    /// 计算打出本牌时因「觉醒牌 / 双态觉醒面」产生的规则潜力消耗（不含卡牌文案显式写的扣潜力）。
    /// </summary>
    public static int GetPotentialCostOnPlay(GohanCard card, Player owner, GohanStance? resolvedDualStance = null)
    {
        if (GohanFuture.IsActive(owner?.Creature) || GohanGrowth.GetRoute(owner) == GohanRoute.Scholar)
        {
            return 0;
        }

        return card.CardKind switch
        {
            GohanCardKind.Awakened => GohanBalance.AwakenedPlayPotentialCost,
            GohanCardKind.Dual => (resolvedDualStance ?? ResolveDualStance(owner)) == GohanStance.Awakened
                ? GohanBalance.AwakenedPlayPotentialCost
                : 0,
            _ => 0,
        };
    }

    /// <summary>当前是否拥有免除觉醒规则潜力消耗的能力（「极限修行」「沙鲁游戏」或「专注」剩余次数）。</summary>
    public static bool HasFreeAwakenedPlay(Player owner)
    {
        var creature = owner?.Creature;
        if (creature == null)
        {
            return false;
        }

        return creature.HasPower<ExtremeTrainingPower>()
            || creature.HasPower<CellGamesPower>()
            || creature.GetPower<FocusPower>()?.HasFreePlayAvailable == true;
    }

    /// <summary>
    /// 计算打出本牌所需的最低潜力门槛（取路线规则门槛与卡牌显式门槛中的较大值）。
    /// 拥有免扣潜力效果（「极限修行」「沙鲁游戏」「专注」）时，觉醒规则门槛临时视为 0。
    /// </summary>
    public static int GetRequiredPotentialToPlay(GohanCard card, Player owner)
    {
        if (GohanFuture.IsActive(owner?.Creature))
        {
            return card.ExplicitRequiredPotential;
        }

        var routeRequired = card.CardKind switch
        {
            GohanCardKind.Awakened => GohanBalance.AwakenedPlayPotentialCost,
            GohanCardKind.Dual when GohanGrowth.GetRoute(owner) == GohanRoute.Fighter => GohanBalance.AwakenedPlayPotentialCost,
            _ => 0,
        };

        if (routeRequired > 0 && HasFreeAwakenedPlay(owner))
        {
            routeRequired = 0;
        }

        return Math.Max(card.ExplicitRequiredPotential, routeRequired);
    }

    /// <summary>
    /// 统一结算觉醒牌 / 双态牌觉醒面打出后的规则潜力消耗；
    /// 优先检查不限次数的「极限修行」「沙鲁游戏」，避免白白消耗「专注」的每回合次数。
    /// </summary>
    internal static async Task SpendAwakenedPotentialCostAsync(
        PlayerChoiceContext choiceContext,
        GohanCard card,
        GohanStance? resolvedDualStance = null)
    {
        var owner = card.Owner;
        var ownerCreature = owner?.Creature;
        if (ownerCreature is not { IsAlive: true } || !CombatManager.Instance.IsInProgress)
        {
            return;
        }

        var cost = GetPotentialCostOnPlay(card, owner, resolvedDualStance);
        if (cost <= 0)
        {
            return;
        }

        if (ownerCreature.GetPower<ExtremeTrainingPower>() is { } extremeTraining)
        {
            extremeTraining.NotifyTriggered();
            return;
        }

        if (ownerCreature.GetPower<CellGamesPower>() is { } cellGames)
        {
            cellGames.NotifyTriggered();
            return;
        }

        var focus = ownerCreature.GetPower<FocusPower>();
        if (focus is { HasFreePlayAvailable: true })
        {
            focus.ConsumeFreePlay();
            return;
        }

        await PotentialPower.SpendAsync(choiceContext, ownerCreature, cost, card);
    }

    public static bool CanPlayByRouteRules(GohanCard card, Player owner)
    {
        if (GohanFuture.IsActive(owner?.Creature))
        {
            if (card.CardKind == GohanCardKind.Timid)
            {
                return false;
            }

            var explicitRequired = card.ExplicitRequiredPotential;
            return explicitRequired <= 0 || PotentialPower.GetSpendable(owner.Creature) >= explicitRequired;
        }

        var route = GohanGrowth.GetRoute(owner);
        if (route == GohanRoute.Scholar && card.CardKind == GohanCardKind.Awakened)
        {
            return false;
        }

        if (route == GohanRoute.Fighter && card.CardKind == GohanCardKind.Timid)
        {
            return false;
        }

        // 只有锻炼线能在懦弱状态打觉醒牌，其余路线必须先觉醒（潜力达到觉醒门槛）。
        if (route != GohanRoute.Fighter && card.CardKind == GohanCardKind.Awakened
            && !PotentialPower.IsAwakened(owner?.Creature))
        {
            return false;
        }

        var requiredPotential = GetRequiredPotentialToPlay(card, owner);
        if (requiredPotential > 0 && PotentialPower.Get(owner?.Creature) < requiredPotential)
        {
            return false;
        }

        return true;
    }

    /// <summary>
    /// 判断卡牌是否按懦弱面结算：单面懦弱牌，或按懦弱面结算的双态牌。
    /// 结算期间优先读 <see cref="GohanDualCard.ResolvingFace"/>，非结算期间读 <see cref="ResolveDualStance"/>；
    /// <paramref name="includeDoubleLife"/> 为 true 时，双面人生下（非未来悟饭）也会把双态牌视为含懦弱面。
    /// </summary>
    public static bool IsTimidCardOrFace(CardModel card, bool includeDoubleLife = false)
    {
        if (card is not GohanCard gohanCard)
        {
            return false;
        }

        if (gohanCard.CardKind == GohanCardKind.Timid)
        {
            return true;
        }

        if (gohanCard is GohanDualCard dual)
        {
            if (dual.ResolvingFace is { } resolvingFace)
            {
                return resolvingFace == GohanStance.Timid;
            }

            var ownerCreature = gohanCard.Owner?.Creature;
            if (includeDoubleLife
                && ownerCreature != null
                && !GohanFuture.IsActive(ownerCreature)
                && ownerCreature.HasPower<DoubleLifePower>())
            {
                return true;
            }

            return ResolveDualStance(gohanCard.Owner) == GohanStance.Timid;
        }

        return false;
    }

    /// <summary>
    /// 战斗内费用修正量：野比饭每回合打出的第一张懦弱面费用 -1。
    /// </summary>
    public static int GetCombatEnergyCostDelta(CardModel card)
    {
        if (!IsTimidCardOrFace(card)
            || GohanGrowth.GetRoute(card.Owner) != GohanRoute.Scholar
            || GohanFuture.IsActive(card.Owner?.Creature)
            || PotentialTrackerPower.HasPlayedTimidThisRound(card.Owner?.Creature))
        {
            return 0;
        }

        return -GohanBalance.ScholarCostReduction;
    }

    /// <summary>锻炼线：单面觉醒牌和双态牌（锻炼线锁在觉醒面）在战斗中视为已升级。</summary>
    public static bool ShouldUpgradeInCombatAsAwakened(CardModel card) =>
        card is GohanCard { CardKind: GohanCardKind.Awakened or GohanCardKind.Dual };
}
