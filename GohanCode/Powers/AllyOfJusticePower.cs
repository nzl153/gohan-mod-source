using BaseLib.Abstracts;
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

/// <summary>
/// 正义的伙伴：在我方回合内，前 3 次懦弱 ↔ 觉醒切换时，抽 2×层数 张牌并获得 1×层数 点能量。
/// 照 <see cref="MakeUpMindPower"/> 校验 <see cref="CombatState.CurrentSide"/>，防止敌方回合挨打跨门槛时误抽牌。
/// </summary>
public sealed class AllyOfJusticePower : CustomPowerModel, IStanceChangeListener
{
    private const string DrawTotalKey = "DrawTotal";
    private const string EnergyTotalKey = "EnergyTotal";
    private const string LimitKey = "Limit";

    private sealed class Data
    {
        public int TriggeredThisTurn;
    }

    public override PowerInstanceType InstanceType => PowerInstanceType.None;
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override string CustomPackedIconPath => GohanAssets.PowerIcon("ally_of_justice");
    public override string CustomBigIconPath => GohanAssets.PowerBigIcon("ally_of_justice");

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar(DrawTotalKey, GohanBalance.AllyOfJusticeDraw),
        new DynamicVar(EnergyTotalKey, GohanBalance.AllyOfJusticeEnergy),
        new DynamicVar(LimitKey, GohanBalance.AllyOfJusticePerTurnLimit),
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromPower<PotentialPower>(),
        HoverTipFactory.ForEnergy(this),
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

    public override Task AfterApplied(Creature applier, CardModel cardSource)
    {
        SyncTotalVars();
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
            SyncTotalVars();
        }

        return Task.CompletedTask;
    }

    public async Task OnStanceChangedAsync(PlayerChoiceContext choiceContext, GohanStance oldStance, GohanStance newStance)
    {
        var data = GetInternalData<Data>();
        if (CombatState?.CurrentSide != CombatSide.Player || data.TriggeredThisTurn >= GohanBalance.AllyOfJusticePerTurnLimit)
        {
            return;
        }

        data.TriggeredThisTurn++;
        Flash();
        await CardPileCmd.Draw(choiceContext, Amount * GohanBalance.AllyOfJusticeDraw, Owner.Player);
        if (!Owner.IsAlive || !CombatManager.Instance.IsInProgress)
        {
            return;
        }

        await PlayerCmd.GainEnergy(Amount * GohanBalance.AllyOfJusticeEnergy, Owner.Player);
    }

    private void SyncTotalVars()
    {
        DynamicVars[DrawTotalKey].BaseValue = Amount * GohanBalance.AllyOfJusticeDraw;
        DynamicVars[EnergyTotalKey].BaseValue = Amount * GohanBalance.AllyOfJusticeEnergy;
    }
}
