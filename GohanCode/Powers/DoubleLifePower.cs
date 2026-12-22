using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace GohanMod.GohanCode.Powers;

/// <summary>
/// 双面人生：本回合内双态牌同时结算懦弱面与觉醒面（由 <see cref="Cards.GohanDualCard"/> 统一执行），回合结束移除。
/// </summary>
public sealed class DoubleLifePower : CustomPowerModel
{
    public override PowerInstanceType InstanceType => PowerInstanceType.None;
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;

    public override string CustomPackedIconPath => GohanAssets.PowerIcon("double_life");
    public override string CustomBigIconPath => GohanAssets.PowerBigIcon("double_life");

    internal void NotifyTriggered() => Flash();

    public override async Task AfterSideTurnEnd(
        PlayerChoiceContext choiceContext,
        CombatSide side,
        IEnumerable<Creature> participants)
    {
        if (participants.Contains(Owner))
        {
            await PowerCmd.Remove(this);
        }
    }
}
