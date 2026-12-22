using BaseLib.Abstracts;
using GohanMod.GohanCode.Potential;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace GohanMod.GohanCode.Powers;

/// <summary>未来反转：每回合第一次从觉醒退回懦弱时，获得格挡并抽 1 张牌。</summary>
public sealed class FutureReversalPower : CustomPowerModel, IStanceChangeListener
{
    public override PowerInstanceType InstanceType => PowerInstanceType.None;
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override string CustomPackedIconPath => GohanAssets.PowerIcon("future_reversal");
    public override string CustomBigIconPath => GohanAssets.PowerBigIcon("future_reversal");

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromPower<PotentialPower>(),
        HoverTipFactory.Static(StaticHoverTip.Block),
    ];

    private sealed class TriggerData
    {
        public bool UsedThisTurn;
        public int Copies;
    }

    // 格挡靠 Amount 叠，抽牌按打出过几张算
    public override Task AfterPowerAmountChanged(PlayerChoiceContext choiceContext, PowerModel power, decimal amount, Creature applier, CardModel cardSource)
    {
        if (power == this && amount > 0)
        {
            GetInternalData<TriggerData>().Copies++;
        }
        return Task.CompletedTask;
    }

    protected override object InitInternalData() => new TriggerData();

    public override Task BeforeSideTurnStart(
        PlayerChoiceContext choiceContext,
        CombatSide side,
        IReadOnlyList<Creature> participants,
        ICombatState combatState)
    {
        if (side == CombatSide.Player)
        {
            GetInternalData<TriggerData>().UsedThisTurn = false;
        }

        return Task.CompletedTask;
    }

    public async Task OnStanceChangedAsync(PlayerChoiceContext choiceContext, GohanStance oldStance, GohanStance newStance)
    {
        var data = GetInternalData<TriggerData>();
        if (oldStance != GohanStance.Awakened || newStance != GohanStance.Timid || data.UsedThisTurn || !Owner.IsAlive)
        {
            return;
        }

        data.UsedThisTurn = true;
        Flash();
        await CreatureCmd.GainBlock(Owner, Amount, ValueProp.Unpowered, null);
        if (Owner.IsAlive && CombatManager.Instance.IsInProgress)
        {
            await CardPileCmd.Draw(choiceContext, GohanBalance.FutureReversalDraw * Math.Max(1, data.Copies), Owner.Player);
        }
    }
}
