using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Multiplayer.Serialization;

namespace GohanMod.GohanCode.Future;

/// <summary>
/// 时光机的联机同步动作，经主机排入出牌阶段队列。
/// </summary>
public sealed class GohanFutureEnterAction(Player player) : GameAction
{
    public Player Player { get; } = player;

    public override ulong OwnerId => Player.NetId;

    public override GameActionType ActionType => GameActionType.CombatPlayPhaseOnly;

    protected override async Task ExecuteAction()
    {
        var relic = Player.GetRelic<TimeMachine>();
        if (relic == null || relic.UsedThisCombat || GohanFuture.IsActive(Player.Creature))
        {
            if (relic != null)
            {
                relic.RequestPending = false;
            }

            return;
        }

        // 跨越敌方回合延迟到达的请求，执行时玩家可能已经倒下。
        if (!Player.Creature.IsAlive)
        {
            relic.RequestPending = false;
            return;
        }

        relic.MarkUsed();
        await GohanFuture.EnterAsync(Player);
    }

    // 回合即将结束时主机可能取消未执行动作，复位本地防连点锁以便下回合重按。
    protected override void CancelAction()
    {
        var relic = Player.GetRelic<TimeMachine>();
        if (relic != null)
        {
            relic.RequestPending = false;
        }
    }

    public override INetAction ToNetAction() => default(NetGohanFutureEnterAction);

    public override string ToString() => $"GohanFutureEnterAction {Player.NetId}";
}

public struct NetGohanFutureEnterAction : INetAction, IPacketSerializable
{
    public GameAction ToGameAction(Player player) => new GohanFutureEnterAction(player);

    public void Serialize(PacketWriter writer)
    {
    }

    public void Deserialize(PacketReader reader)
    {
    }

    public override string ToString() => "NetGohanFutureEnterAction";
}
