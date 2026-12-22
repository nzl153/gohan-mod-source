using BaseLib.Abstracts;
using GohanMod.GohanCode.Potential;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;

namespace GohanMod.GohanCode.Powers;

public sealed class FocusPower : CustomPowerModel
{
    private sealed class FocusData
    {
        public int UsedThisTurn;
    }

    public override PowerInstanceType InstanceType => PowerInstanceType.None;
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override int DisplayAmount => Math.Max(0, Amount - GetInternalData<FocusData>().UsedThisTurn);

    public override string CustomPackedIconPath => GohanAssets.PowerIcon("focus");
    public override string CustomBigIconPath => GohanAssets.PowerBigIcon("focus");

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromPower<PotentialPower>(),
    ];

    public bool HasFreePlayAvailable => GetInternalData<FocusData>().UsedThisTurn < Amount;

    protected override object InitInternalData() => new FocusData();

    public void ConsumeFreePlay()
    {
        GetInternalData<FocusData>().UsedThisTurn++;
        Flash();
        InvokeDisplayAmountChanged();
    }

    public override Task BeforeSideTurnStart(
        PlayerChoiceContext choiceContext,
        CombatSide side,
        IReadOnlyList<Creature> participants,
        ICombatState combatState)
    {
        if (side == CombatSide.Player && participants.Contains(Owner))
        {
            GetInternalData<FocusData>().UsedThisTurn = 0;
            InvokeDisplayAmountChanged();
        }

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
            InvokeDisplayAmountChanged();
        }

        return Task.CompletedTask;
    }
}
