using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace GohanMod.GohanCode.Powers;

/// <summary>每次出牌序列只计首段，避免复制与回响重复计数。</summary>
public sealed class InOneBreathPower : CustomPowerModel
{
    private sealed class FlowData
    {
        public bool TriggeredThisTurn;
    }

    private const string CardPlayKey = "CardPlay";

    public override PowerInstanceType InstanceType => PowerInstanceType.None;
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override int DisplayAmount => GetInternalData<FlowData>().TriggeredThisTurn
        ? 0
        : Math.Max(0, GohanBalance.InOneBreathCardThreshold - CardsPlayedThisTurn);

    public override string CustomPackedIconPath => GohanAssets.PowerIcon("in_one_breath");
    public override string CustomBigIconPath => GohanAssets.PowerBigIcon("in_one_breath");

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar(CardPlayKey, GohanBalance.InOneBreathCardThreshold),
    ];

    private int CardsPlayedThisTurn => CombatManager.Instance.History.CardPlaysFinished.Count(c =>
        c.HappenedThisTurn(Owner.CombatState)
        && c.CardPlay.Player == Owner.Player
        && c.CardPlay.IsFirstInSeries);

    protected override object InitInternalData() => new FlowData();

    public override Task AfterApplied(Creature applier, CardModel cardSource)
    {
        // 若在本回合已打出 ≥ 4 张牌后才挂载本能力，本回合不再于第 5 张及之后补触发。
        if (CardsPlayedThisTurn >= GohanBalance.InOneBreathCardThreshold)
        {
            GetInternalData<FlowData>().TriggeredThisTurn = true;
        }

        InvokeDisplayAmountChanged();
        return Task.CompletedTask;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Card.Owner != Owner.Player || !cardPlay.IsFirstInSeries)
        {
            return;
        }

        var data = GetInternalData<FlowData>();
        if (data.TriggeredThisTurn)
        {
            return;
        }

        InvokeDisplayAmountChanged();
        if (CardsPlayedThisTurn >= GohanBalance.InOneBreathCardThreshold)
        {
            data.TriggeredThisTurn = true;
            Flash();
            InvokeDisplayAmountChanged();
            await CardPileCmd.Draw(choiceContext, Amount, Owner.Player);
        }
    }

    public override Task AfterSideTurnEnd(
        PlayerChoiceContext choiceContext,
        CombatSide side,
        IEnumerable<Creature> participants)
    {
        if (participants.Contains(Owner))
        {
            GetInternalData<FlowData>().TriggeredThisTurn = false;
            InvokeDisplayAmountChanged();
        }

        return Task.CompletedTask;
    }

    public override Task AfterSideTurnStart(
        CombatSide side,
        IReadOnlyList<Creature> participants,
        ICombatState combatState)
    {
        if (participants.Contains(Owner))
        {
            InvokeDisplayAmountChanged();
        }

        return Task.CompletedTask;
    }
}
