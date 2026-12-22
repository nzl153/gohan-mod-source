#nullable enable
using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Random;

namespace GohanMod.GohanCode.Monsters;

public sealed class PetrificationPower : CustomPowerModel
{
    private int? _turnSeed;

    public override PowerType Type => PowerType.Debuff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string CustomPackedIconPath => GohanAssets.PowerIconOrFallback("dabura_petrify", ModelDb.Power<ChainsOfBindingPower>().PackedIconPath);
    public override string CustomBigIconPath => GohanAssets.PowerBigIconOrFallback("dabura_petrify", ModelDb.Power<ChainsOfBindingPower>().ResolvedBigIconPath);
    protected override IEnumerable<IHoverTip> ExtraHoverTips => HoverTipFactory.FromAffliction<Petrified>();

    public override Task BeforeSideTurnStart(PlayerChoiceContext choiceContext, CombatSide side,
        IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (side == CombatSide.Player && Owner.IsAlive && participants.Contains(Owner))
        {
            // 抽牌可能等待联机选择，先在顺序执行的钩子里取种子。
            _turnSeed = combatState.RunState.Rng.CombatCardSelection.NextInt();
        }

        return Task.CompletedTask;
    }

    public override async Task AfterPlayerTurnStartLate(PlayerChoiceContext choiceContext, Player player)
    {
        if (player.Creature != Owner || !Owner.IsAlive || _turnSeed is not int seed)
        {
            return;
        }

        _turnSeed = null;
        var rng = new Rng((ulong)seed);
        var petrified = ModelDb.Affliction<Petrified>();
        var eligible = PileType.Hand.GetPile(player).Cards.Where(petrified.CanAfflict).ToList();
        int remaining = Amount;
        while (remaining > 0 && eligible.Count > 0)
        {
            int index = rng.NextInt(eligible.Count);
            var card = eligible[index];
            eligible.RemoveAt(index);
            if (await CardCmd.Afflict<Petrified>(card, 1) != null)
            {
                EnemyPresenter.Petrify(card);
                remaining--;
            }
        }
    }
}
