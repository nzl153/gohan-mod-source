using BaseLib.Abstracts;
using GohanMod.GohanCode.Cards;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace GohanMod.GohanCode.Powers;

/// <summary>
/// 学以致用：每打出一张懦弱面（含懦弱牌、以懦弱面或「双面人生」结算的双态牌）或学习牌，获得等量格挡。
/// 参照原版残影在 <see cref="BeforeCardPlayed"/> 捕获出牌前的状态，防止牌效中途改动潜力导致误判。
/// </summary>
public sealed class ApplyKnowledgePower : CustomPowerModel
{
    private sealed class TriggerData
    {
        public readonly Dictionary<CardModel, int> BlockForPlayedCards = new();
    }

    public override PowerInstanceType InstanceType => PowerInstanceType.None;
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override string CustomPackedIconPath => GohanAssets.PowerIcon("apply_knowledge");
    public override string CustomBigIconPath => GohanAssets.PowerBigIcon("apply_knowledge");

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.Static(StaticHoverTip.Block),
    ];

    protected override object InitInternalData() => new TriggerData();

    public override Task BeforeCardPlayed(CardPlay cardPlay)
    {
        var card = cardPlay.Card;
        if (card.Owner?.Creature != Owner || !MatchesTrigger(card))
        {
            return Task.CompletedTask;
        }

        GetInternalData<TriggerData>().BlockForPlayedCards[card] = Amount;
        return Task.CompletedTask;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Card.Owner?.Creature == Owner
            && GetInternalData<TriggerData>().BlockForPlayedCards.Remove(cardPlay.Card, out var block)
            && block > 0)
        {
            await CreatureCmd.GainBlock(Owner, block, ValueProp.Unpowered, null, fast: true);
        }
    }

    private bool MatchesTrigger(CardModel card) =>
        GohanCardRules.IsTimidCardOrFace(card, includeDoubleLife: true);
}
