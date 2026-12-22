#nullable enable
using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

namespace GohanMod.GohanCode.Monsters;

public sealed class Petrified : AfflictionModel, ICustomModel
{
    public override bool HasExtraCardText => true;
    public override bool CanAfflictUnplayableCards => false;

    // 石化的牌本回合不能打出；被弃掉或消耗就不算进黑暗之火段数，回合结束统一解除。
    public override bool ShouldPlay(CardModel card, AutoPlayType autoPlayType) => !HasCard || card != Card;

    public override Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (HasCard && participants.Contains(Card.Owner.Creature))
        {
            CardCmd.ClearAffliction(Card);
        }

        return Task.CompletedTask;
    }
}
