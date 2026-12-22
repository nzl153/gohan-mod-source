using BaseLib.Abstracts;
using GohanMod.GohanCode.Forms;
using GohanMod.GohanCode.Future;
using GohanMod.GohanCode.Growth;
using GohanMod.GohanCode.Potential;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace GohanMod.GohanCode.Powers;

/// <summary>成年悟饭获得或花费潜力时累积狂暴。达 GohanBalance.BeastRageThreshold 时每场发放一次变身牌。</summary>
public sealed class GohanRagePower : CustomPowerModel
{
    private const string ThresholdKey = "Threshold";
    private const string TriggeredKey = "Triggered";

    public override PowerInstanceType InstanceType => PowerInstanceType.None;
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override string CustomPackedIconPath =>
        GohanAssets.PowerIconOrFallback("gohan_rage", GohanAssets.PowerIcon("fear_to_fury"));

    public override string CustomBigIconPath =>
        GohanAssets.PowerBigIconOrFallback("gohan_rage", GohanAssets.PowerBigIcon("fear_to_fury"));

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar(ThresholdKey, GohanBalance.BeastRageThreshold),
        new DynamicVar(TriggeredKey, 0m),
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromPower<PotentialPower>(),
    ];

    public static async Task AddAsync(PlayerChoiceContext choiceContext, Creature target, int amount)
    {
        if (amount <= 0
            || !CombatManager.Instance.IsInProgress
            || !target.IsAlive
            || GohanFuture.IsActive(target)
            || GohanGrowth.GetAge(target.Player) != GohanAge.Adult
            || GohanFormState.IsBeast(target)
            || PotentialTrackerPower.HasGrantedBeastCardThisCombat(target))
        {
            return;
        }

        await PowerCmd.Apply<GohanRagePower>(choiceContext, target, amount, target, null);
    }

    public override Task AfterApplied(Creature applier, CardModel cardSource)
    {
        SyncTriggeredVar();
        return Task.CompletedTask;
    }

    public override Task AfterPowerAmountChanged(
        PlayerChoiceContext choiceContext,
        PowerModel power,
        decimal amount,
        Creature applier,
        CardModel cardSource)
    {
        if (power == this)
        {
            SyncTriggeredVar();
        }

        return Task.CompletedTask;
    }

    internal void MarkTriggered()
    {
        DynamicVars[TriggeredKey].BaseValue = 1m;
    }

    private void SyncTriggeredVar()
    {
        DynamicVars[TriggeredKey].BaseValue =
            Amount >= GohanBalance.BeastRageThreshold || PotentialTrackerPower.HasGrantedBeastCardThisCombat(Owner)
                ? 1m
                : 0m;
    }
}
