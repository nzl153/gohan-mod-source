using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace GohanMod.GohanCode.Powers;

/// <summary>
/// 舞空术觉醒面增益：本回合下一张攻击牌额外造成等量伤害，回合结束若未使用则消失。
/// </summary>
public sealed class FlightMomentumPower : CustomPowerModel
{
    private sealed class AttackTrackingData
    {
        public AttackCommand CommandToModify;
        public int AmountWhenAttackStarted;
    }

    public override PowerInstanceType InstanceType => PowerInstanceType.None;
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override string CustomPackedIconPath => GohanAssets.PowerIcon("flight_momentum");
    public override string CustomBigIconPath => GohanAssets.PowerBigIcon("flight_momentum");

    protected override object InitInternalData() => new AttackTrackingData();

    public override Task BeforeAttack(AttackCommand command)
    {
        if (command.Attacker != Owner || !command.DamageProps.IsPoweredAttack()
            || command.ModelSource is not CardModel { Type: CardType.Attack })
        {
            return Task.CompletedTask;
        }

        var data = GetInternalData<AttackTrackingData>();
        if (data.CommandToModify != null)
        {
            return Task.CompletedTask;
        }

        data.CommandToModify = command;
        data.AmountWhenAttackStarted = Amount;
        return Task.CompletedTask;
    }

    public override decimal ModifyDamageAdditive(
        Creature target,
        decimal amount,
        ValueProp props,
        Creature dealer,
        CardModel cardSource,
        CardPlay cardPlay)
    {
        if (dealer != Owner || !props.IsPoweredAttack() || cardSource?.Type != CardType.Attack)
        {
            return 0m;
        }

        var data = GetInternalData<AttackTrackingData>();
        if (data.CommandToModify != null && cardSource != data.CommandToModify.ModelSource)
        {
            return 0m;
        }

        return Amount;
    }

    public override async Task AfterAttack(PlayerChoiceContext choiceContext, AttackCommand command)
    {
        var data = GetInternalData<AttackTrackingData>();
        if (command == data.CommandToModify)
        {
            data.CommandToModify = null;
            await PowerCmd.ModifyAmount(choiceContext, this, -data.AmountWhenAttackStarted, null, null);
        }
    }

    public override async Task AfterSideTurnEnd(
        PlayerChoiceContext choiceContext,
        CombatSide side,
        IEnumerable<Creature> participants)
    {
        if (side == CombatSide.Player && participants.Contains(Owner))
        {
            await PowerCmd.Remove(this);
        }
    }
}
