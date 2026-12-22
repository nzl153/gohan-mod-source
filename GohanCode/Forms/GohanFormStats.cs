using GohanMod.GohanCode.Potential;
using GohanMod.GohanCode.Powers;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

namespace GohanMod.GohanCode.Forms;

/// <summary>
/// 变身类能力的力量/敏捷增量施加与退出收回工具。
/// 收回自身加成时不走 PowerCmd.Apply 负值，避免被神器（ArtifactPower）误当减益拦截造成属性永久泄露。
/// </summary>
internal static class GohanFormStats
{
    public static async Task<int> ApplyOwnedBonusAsync<T>(
        PlayerChoiceContext choiceContext,
        Creature target,
        int amount,
        CardModel cardSource)
        where T : PowerModel
    {
        if (amount <= 0 || !target.IsAlive || !CombatManager.Instance.IsInProgress)
        {
            return 0;
        }

        var before = target.GetPower<T>()?.Amount ?? 0;
        await PowerCmd.Apply<T>(choiceContext, target, amount, target, cardSource);
        var after = target.GetPower<T>()?.Amount ?? 0;
        return after > before ? after - before : 0;
    }

    public static async Task RollbackOwnedBonusAsync<T>(Creature owner, int amount)
        where T : PowerModel
    {
        if (amount <= 0 || owner == null || !owner.IsAlive)
        {
            return;
        }

        if (owner.GetPower<T>() is { } statPower)
        {
            statPower.SetAmount(statPower.Amount - amount);
            if (statPower.ShouldRemoveDueToAmount())
            {
                await PowerCmd.Remove(statPower);
            }

            return;
        }

        // 若加完正向属性后又吃敌方减益导致属性恰好归零被移除，退变身仍须归还负值且绕过神器拦截。
        var negative = ModelDb.Power<T>().ToMutable();
        negative.ApplyInternal(owner, -amount, silent: false);
    }

    /// <summary>
    /// 按带符号增量施加形态力/敏：正数走常规 PowerCmd.Apply，负数走 RollbackOwnedBonusAsync 绕过神器拦截，
    /// 避免未来悟饭一阶 -1 敏捷被神器吞掉或错扣神器。
    /// </summary>
    public static async Task ApplySignedBonusAsync<T>(
        PlayerChoiceContext choiceContext,
        Creature target,
        int delta,
        CardModel cardSource = null)
        where T : PowerModel
    {
        if (delta == 0 || target == null || !target.IsAlive || !CombatManager.Instance.IsInProgress)
        {
            return;
        }

        if (delta > 0)
        {
            await PowerCmd.Apply<T>(choiceContext, target, delta, target, cardSource);
        }
        else
        {
            await RollbackOwnedBonusAsync<T>(target, -delta);
        }
    }

    /// <summary>
    /// 进入更高阶变身或彩蛋形态前，统一收回被替换的旧形态加成（觉醒超赛加成、沙鲁超二、神饭、野兽、赛亚超人装）。
    /// </summary>
    public static async Task ClearSupersededFormsAsync(
        Creature owner,
        bool removeCellSuperSaiyan2,
        bool removeUltimate,
        bool removeBeast = false,
        bool removeSaiyamanSuit = false)
    {
        if (owner == null || !owner.IsAlive)
        {
            return;
        }

        if (owner.GetPower<PotentialTrackerPower>() is { } tracker)
        {
            await tracker.ClearAwakeningBonusAsync();
        }

        if (removeCellSuperSaiyan2 && owner.HasPower<CellSuperSaiyan2Power>())
        {
            await PowerCmd.Remove<CellSuperSaiyan2Power>(owner);
        }

        if (removeUltimate && owner.HasPower<UltimateFormPower>())
        {
            await PowerCmd.Remove<UltimateFormPower>(owner);
        }

        if (removeBeast && owner.HasPower<BeastFormPower>())
        {
            await PowerCmd.Remove<BeastFormPower>(owner);
        }

        if (removeSaiyamanSuit && owner.HasPower<SaiyamanSuitPower>())
        {
            Presentation.GohanCombatPresentation.FindPresenter(owner)?.ExpectTransformAfterSuitOff();
            await PowerCmd.Remove<SaiyamanSuitPower>(owner);
        }
    }
}
