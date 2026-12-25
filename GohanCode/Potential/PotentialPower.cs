using BaseLib.Abstracts;
using Godot;
using GohanMod.GohanCode.Future;
using GohanMod.GohanCode.Growth;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace GohanMod.GohanCode.Potential;

/// <summary>
/// 潜力的增减统一经过 AddAsync / SpendAsync，跨觉醒门槛后由 PotentialTrackerPower 同步形态和通知。
/// 觉醒、爆发门槛和消耗量在 GohanBalance 的能力与角色牌段。
/// </summary>
public sealed class PotentialPower : CustomPowerModel
{
    private const string ThresholdKey = "Threshold";
    private const string BurstThresholdKey = "BurstThreshold";
    private const string IsAwakenedKey = "IsAwakened";
    private const string RouteKey = "Route";
    private const string AgeKey = "Age";

    private static readonly string PackedFallback =
        ImageHelper.GetImagePath("atlases/power_atlas.sprites/strength_power.tres");

    private static readonly string BigFallback =
        ImageHelper.GetImagePath("powers/strength_power.png");

    public override PowerInstanceType InstanceType => PowerInstanceType.None;
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override string CustomPackedIconPath
    {
        get
        {
            var path = GohanAssets.PowerIcon("potential");
            return ResourceLoader.Exists(path) ? path : PackedFallback;
        }
    }

    public override string CustomBigIconPath
    {
        get
        {
            var path = GohanAssets.PowerBigIcon("potential");
            return ResourceLoader.Exists(path) ? path : BigFallback;
        }
    }

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar(ThresholdKey, GohanBalance.AwakenThreshold),
        new DynamicVar(BurstThresholdKey, GohanBalance.BurstThreshold),
        new DynamicVar(IsAwakenedKey, 0m),
        new DynamicVar(RouteKey, 0m),
        new DynamicVar(AgeKey, 0m),
        new DynamicVar("BurstStrength", GohanBalance.NamekBurstStrength),
        new DynamicVar("BurstDexterity", GohanBalance.NamekBurstDexterity),
    ];

    public static int Get(Creature creature) => creature?.GetPowerAmount<PotentialPower>() ?? 0;

    /// <summary>当前可供「扣除潜力」类效果校验与消耗的资源层数（常规读潜力，未来悟饭读决意）。</summary>
    public static int GetSpendable(Creature creature) =>
        GohanFuture.IsActive(creature) ? ResolvePower.Get(creature) : Get(creature);

    public static bool IsAwakened(Creature creature) =>
        !GohanFuture.IsActive(creature) && Get(creature) >= GohanBalance.AwakenThreshold;

    public static GohanStance GetStance(Creature creature) =>
        IsAwakened(creature) ? GohanStance.Awakened : GohanStance.Timid;

    public static async Task AddAsync(
        PlayerChoiceContext choiceContext,
        Creature target,
        int amount,
        CardModel cardSource)
    {
        if (amount <= 0 || !CombatManager.Instance.IsInProgress || !target.IsAlive)
        {
            return;
        }

        if (GohanFuture.IsActive(target))
        {
            await ResolvePower.AddAsync(choiceContext, target, amount, cardSource);
            return;
        }

        await PowerCmd.Apply<PotentialPower>(choiceContext, target, amount, target, cardSource);
    }

    public static async Task<int> SpendAsync(
        PlayerChoiceContext choiceContext,
        Creature target,
        int amount,
        CardModel cardSource)
    {
        if (amount <= 0 || !CombatManager.Instance.IsInProgress || !target.IsAlive)
        {
            return 0;
        }

        if (GohanFuture.IsActive(target))
        {
            // 决意是未来形态的升阶进度，只增不减。
            return 0;
        }

        var actual = Math.Min(Get(target), amount);
        if (actual <= 0)
        {
            return 0;
        }

        // PotentialPower 为 Buff 且 AllowNegative=false，ArtifactPower 不会拦截减层；归零时由引擎自动移除。
        await PowerCmd.Apply<PotentialPower>(choiceContext, target, -actual, target, cardSource);
        return actual;
    }

    public override Task AfterApplied(Creature applier, CardModel cardSource)
    {
        SyncAwakenedVar();
        return Task.CompletedTask;
    }

    public override Task AfterPowerAmountChanged(
        PlayerChoiceContext choiceContext,
        PowerModel power,
        decimal amount,
        Creature applier,
        CardModel cardSource)
    {
        if (power == this || power is GohanMod.GohanCode.Powers.GokusTrustPower)
        {
            SyncAwakenedVar();
        }

        return Task.CompletedTask;
    }

    public override Task AfterRemoved(Creature oldOwner)
    {
        // 直接 PowerCmd.Remove 移除潜力时不会触发 AfterPowerAmountChanged，这里补同步一次状态切换。
        return oldOwner.GetPower<PotentialTrackerPower>()?.SyncStanceAsync(new ThrowingPlayerChoiceContext())
            ?? Task.CompletedTask;
    }

    private void SyncAwakenedVar()
    {
        DynamicVars[IsAwakenedKey].BaseValue = Amount >= GohanBalance.AwakenThreshold ? 1m : 0m;
        DynamicVars[BurstThresholdKey].BaseValue = PotentialTrackerPower.BurstThresholdFor(Owner);
        DynamicVars[RouteKey].BaseValue = (int)GohanGrowth.GetRoute(Owner.Player);
        DynamicVars[AgeKey].BaseValue = (int)GohanGrowth.GetAge(Owner.Player);
    }
}
