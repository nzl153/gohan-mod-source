using BaseLib.Abstracts;
using GohanMod.GohanCode.Cards;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

namespace GohanMod.GohanCode.Powers;

public sealed class GohanNotebookPower : CustomPowerModel
{
    private sealed class TurnData
    {
        public int UsedThisTurn;
    }

    public override PowerInstanceType InstanceType => PowerInstanceType.None;
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override int DisplayAmount => Math.Max(0, Amount - GetInternalData<TurnData>().UsedThisTurn);

    public override string CustomPackedIconPath => GohanAssets.PowerIcon("gohan_notebook");
    public override string CustomBigIconPath => GohanAssets.PowerBigIcon("gohan_notebook");

    protected override object InitInternalData() => new TurnData();

    public override Task BeforeSideTurnStart(
        PlayerChoiceContext choiceContext,
        CombatSide side,
        IReadOnlyList<Creature> participants,
        ICombatState combatState)
    {
        if (side == CombatSide.Player && participants.Contains(Owner))
        {
            GetInternalData<TurnData>().UsedThisTurn = 0;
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

    public override int ModifyCardPlayCount(CardModel card, Creature target, int playCount)
    {
        if (card.Owner?.Creature != Owner || !MatchesCard(card))
        {
            return playCount;
        }

        return GetInternalData<TurnData>().UsedThisTurn < Amount ? playCount + GohanBalance.NotebookExtraPlaysPerTrigger : playCount;
    }

    public override Task AfterModifyingCardPlayCount(CardModel card)
    {
        GetInternalData<TurnData>().UsedThisTurn++;
        Flash();
        InvokeDisplayAmountChanged();
        return Task.CompletedTask;
    }

    private bool MatchesCard(CardModel card) =>
        GohanCardRules.IsTimidCardOrFace(card, includeDoubleLife: true);
}
