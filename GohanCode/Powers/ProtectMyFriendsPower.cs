using BaseLib.Abstracts;
using GohanMod.GohanCode.Potential;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace GohanMod.GohanCode.Powers;

public sealed class ProtectMyFriendsPower : CustomPowerModel
{
    private const string LimitKey = "Limit";

    private sealed class Data
    {
        public int TriggeredThisTurn;
    }

    public override PowerInstanceType InstanceType => PowerInstanceType.None;
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override string CustomPackedIconPath => GohanAssets.PowerIcon("protect_my_friends");
    public override string CustomBigIconPath => GohanAssets.PowerBigIcon("protect_my_friends");

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar(LimitKey, GohanBalance.ProtectMyFriendsPerTurnLimit),
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromPower<PotentialPower>(),
    ];

    protected override object InitInternalData() => new Data();

    public override Task BeforeSideTurnStart(
        PlayerChoiceContext choiceContext,
        CombatSide side,
        IReadOnlyList<Creature> participants,
        ICombatState combatState)
    {
        if (side == CombatSide.Player)
        {
            GetInternalData<Data>().TriggeredThisTurn = 0;
        }

        return Task.CompletedTask;
    }

    // 用 AfterDamageGiven：队友被一下打倒时引擎不发 AfterDamageReceived。
    public override async Task AfterDamageGiven(
        PlayerChoiceContext choiceContext,
        Creature dealer,
        DamageResult result,
        ValueProp props,
        Creature target,
        CardModel cardSource)
    {
        var data = GetInternalData<Data>();
        if (target == Owner
            || !target.IsPlayer
            || target.Side != Owner.Side
            || result.UnblockedDamage <= 0
            || !props.IsPoweredAttack()
            || data.TriggeredThisTurn >= GohanBalance.ProtectMyFriendsPerTurnLimit
            || !Owner.IsAlive
            || !CombatManager.Instance.IsInProgress)
        {
            return;
        }

        data.TriggeredThisTurn++;
        Flash();
        await PotentialPower.AddAsync(choiceContext, Owner, Amount, null);
    }
}
