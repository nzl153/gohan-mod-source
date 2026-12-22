using BaseLib.Abstracts;
using BaseLib.Common.Rewards.LinkedRewardSet;
using GohanMod.GohanCode.Cards;
using GohanMod.GohanCode.Potential;
using GohanMod.GohanCode.Rewards;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;

namespace GohanMod.GohanCode.Growth;

/// <summary>
/// 悟饭全局局内钩子（不依赖四星球帽子，帽子被事件换走仍正常运作）：
/// 1) 每场战斗开始前为每位悟饭挂载 <see cref="PotentialTrackerPower"/>；
/// 2) 每场战斗胜利后累计精英/Boss 成长进度，并在奖励页挂载必选「学习 / 锻炼」互斥二选一；
/// 3) 未完成学习/锻炼二选一时拦截跳过奖励页与地图通行。
/// </summary>
public sealed class GohanRunHooks() : CustomSingletonModel(HookType.Run)
{
    public override async Task BeforeCombatStart()
    {
        var runState = RunManager.Instance?.DebugOnlyGetState();
        if (runState == null)
        {
            return;
        }

        var ctx = new ThrowingPlayerChoiceContext();
        foreach (var player in runState.Players)
        {
            if (GohanGrowth.IsGohan(player) && player.Creature.IsAlive)
            {
                await PotentialTrackerPower.EnsureAttachedAsync(ctx, player.Creature);
            }
        }
    }

    public override async Task AfterCombatVictory(CombatRoom room)
    {
        var runState = room.CombatState.RunState;
        if (runState == null)
        {
            return;
        }

        var shouldOfferChoice = room.Encounter.ShouldGiveRewards && !IsFinalRunBoss(runState, room);
        foreach (var player in runState.Players)
        {
            if (!GohanGrowth.IsGohan(player))
            {
                continue;
            }

            GohanGrowth.RecordCombatVictoryProgress(player, room.RoomType, runState.CurrentActIndex);

            if (shouldOfferChoice)
            {
                GohanGrowth.MarkPendingChoice(player);
                GohanGrowth.RollGrowthOffers(player);
                var linked = new CustomLinkedRewardSet(
                    new List<Reward> { new GohanStudyReward(player), new GohanTrainReward(player) },
                    player,
                    LinkedRewardType.Exclusive);
                room.AddExtraReward(player, linked);
            }
            else
            {
                await GohanGrowth.ResolvePendingGrowthAsync(player);
            }
        }
    }

    // 商店抽牌缺少某个稀有度与类型组合会抛异常，调用时只补当前缺的组合。
    public override IEnumerable<CardModel> ModifyMerchantCardPool(Player player, IEnumerable<CardModel> options)
    {
        var list = options.ToList();
        if (!GohanGrowth.IsGohan(player) || !list.Any(c => c is GohanCard))
        {
            return list;
        }

        var covered = list.Select(c => (c.Rarity, c.Type)).ToHashSet();
        var borrowed = ModelDb.CardPool<IroncladCardPool>().AllCards
            .Where(c => c.Rarity is CardRarity.Common or CardRarity.Uncommon or CardRarity.Rare
                        && !covered.Contains((c.Rarity, c.Type)));
        return list.Concat(borrowed);
    }

    public override async Task BeforeRoomEntered(AbstractRoom room)
    {
        // 读档回到已结算的战后奖励页时保留 PendingChoice，让玩家继续完成二选一。
        if (room is CombatRoom { IsPreFinished: true })
        {
            return;
        }

        await GohanGrowth.FlushOnRoomEnteredAsync(RunManager.Instance?.DebugOnlyGetState());
    }

    private static bool IsFinalRunBoss(IRunState runState, CombatRoom room)
    {
        if (room.RoomType != RoomType.Boss || runState.CurrentActIndex < runState.Acts.Count - 1)
        {
            return false;
        }

        var map = runState.Map;
        var isSecondBoss = map.SecondBossMapPoint != null && runState.CurrentMapCoord == map.SecondBossMapPoint.coord;
        var isOnlyBoss = map.SecondBossMapPoint == null && runState.CurrentMapCoord == map.BossMapPoint.coord;
        return isSecondBoss || isOnlyBoss;
    }
}
