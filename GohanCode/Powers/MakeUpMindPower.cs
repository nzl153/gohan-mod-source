using BaseLib.Abstracts;
using GohanMod.GohanCode.Potential;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;

namespace GohanMod.GohanCode.Powers;

public sealed class MakeUpMindPower : CustomPowerModel, IStanceChangeListener
{
    private sealed class TurnTriggerData
    {
        public bool TriggeredThisTurn;
    }

    public override PowerInstanceType InstanceType => PowerInstanceType.None;
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override string CustomPackedIconPath => GohanAssets.PowerIcon("make_up_mind");
    public override string CustomBigIconPath => GohanAssets.PowerBigIcon("make_up_mind");

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromPower<PotentialPower>(),
    ];

    protected override object InitInternalData() => new TurnTriggerData();

    public override Task BeforeSideTurnStart(
        PlayerChoiceContext choiceContext,
        CombatSide side,
        IReadOnlyList<Creature> participants,
        ICombatState combatState)
    {
        if (side == CombatSide.Player && participants.Contains(Owner))
        {
            GetInternalData<TurnTriggerData>().TriggeredThisTurn = false;
        }

        return Task.CompletedTask;
    }

    public async Task OnStanceChangedAsync(PlayerChoiceContext choiceContext, GohanStance oldStance, GohanStance newStance)
    {
        var data = GetInternalData<TurnTriggerData>();
        // 敌方回合挨打跨过门槛不算，否则会在敌方回合抽牌并吃掉我方回合的次数。
        if (data.TriggeredThisTurn || CombatState?.CurrentSide != CombatSide.Player)
        {
            return;
        }

        data.TriggeredThisTurn = true;
        Flash();
        await CardPileCmd.Draw(choiceContext, Amount, Owner.Player);
    }
}
