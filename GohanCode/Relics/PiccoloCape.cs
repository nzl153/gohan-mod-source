using GohanMod.GohanCode.Potential;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.ValueProps;

namespace GohanMod.GohanCode.Relics;

/// <summary>比克的披风（只从事件「荒野里的六个月」获得）：每回合首次失去潜力时获得格挡。</summary>
public sealed class PiccoloCape : GohanRelic
{
    private bool _triggeredThisTurn;

    public override RelicRarity Rarity => RelicRarity.Shop;
    public override bool IsAllowedInShops => false;
    protected override string ArtName => "piccolo_cape";

#if STS2_V113
    protected override bool IsAllowedInternal(IRunState runState) => false;
#else
    public override bool IsAllowed(IRunState runState) => false;
#endif

    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(GohanBalance.PiccoloCapeBlock, ValueProp.Unpowered)];

    public override Task BeforeSideTurnStart(PlayerChoiceContext choiceContext, CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (side == CombatSide.Player)
        {
            _triggeredThisTurn = false;
        }

        return Task.CompletedTask;
    }

    public override async Task AfterPowerAmountChanged(PlayerChoiceContext choiceContext, PowerModel power, decimal amount, Creature applier, CardModel cardSource)
    {
        if (_triggeredThisTurn || amount >= 0 || power is not PotentialPower || power.Owner != Owner.Creature || !Owner.Creature.IsAlive)
        {
            return;
        }

        _triggeredThisTurn = true;
        Flash();
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block.BaseValue, ValueProp.Unpowered, null);
    }
}
