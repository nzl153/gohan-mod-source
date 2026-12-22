using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.ValueProps;

namespace GohanMod.GohanCode.Relics;

/// <summary>栽培人的种子（只从精英「栽培人」掉落，谁都能拿）：每场战斗第 3 回合开始时种子长出来自爆，打随机敌人。</summary>
public sealed class SaibamanSeed : GohanRelic
{
    private bool _poppedThisCombat;

    public override RelicRarity Rarity => RelicRarity.Shop;
    public override bool IsAllowedInShops => false;
    protected override string ArtName => "saibaman_seed";

#if STS2_V113
    protected override bool IsAllowedInternal(IRunState runState) => false;
#else
    public override bool IsAllowed(IRunState runState) => false;
#endif

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("Turn", GohanBalance.SaibamanSeedTurn),
        new DamageVar(GohanBalance.SaibamanSeedDamage, ValueProp.Unpowered),
    ];

    public override Task BeforeCombatStart()
    {
        _poppedThisCombat = false;
        return Task.CompletedTask;
    }

    public override async Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (_poppedThisCombat || side != CombatSide.Player || combatState.RoundNumber != GohanBalance.SaibamanSeedTurn || !Owner.Creature.IsAlive)
        {
            return;
        }

        var targets = combatState.HittableEnemies.Where(static e => e.IsAlive).ToList();
        if (targets.Count == 0)
        {
            return;
        }

        _poppedThisCombat = true;
        var target = Owner.RunState.Rng.CombatTargets.NextItem(targets);
        Flash();
        Monsters.SaibamanVisuals.SeedBurst(target);
        await CreatureCmd.Damage(new ThrowingPlayerChoiceContext(), target, DynamicVars.Damage.BaseValue, ValueProp.Unpowered, Owner.Creature);
    }
}
