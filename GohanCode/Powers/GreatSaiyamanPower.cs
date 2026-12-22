using BaseLib.Abstracts;
using GohanMod.GohanCode.Potential;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.ValueProps;

namespace GohanMod.GohanCode.Powers;

public sealed class GreatSaiyamanPower : CustomPowerModel, IStanceChangeListener
{
    public override PowerInstanceType InstanceType => PowerInstanceType.None;
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override string CustomPackedIconPath => GohanAssets.PowerIcon("great_saiyaman");
    public override string CustomBigIconPath => GohanAssets.PowerBigIcon("great_saiyaman");

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromPower<PotentialPower>(),
        HoverTipFactory.Static(StaticHoverTip.Block),
    ];

    public async Task OnStanceChangedAsync(PlayerChoiceContext choiceContext, GohanStance oldStance, GohanStance newStance)
    {
        Flash();
        await CreatureCmd.GainBlock(Owner, Amount, ValueProp.Unpowered, null);
        if (!Owner.IsAlive || !CombatManager.Instance.IsInProgress || CombatState == null)
        {
            return;
        }

        var enemies = CombatState.HittableEnemies.Where(static e => e.IsAlive).ToList();
        if (enemies.Count == 0)
        {
            return;
        }

        var target = enemies.Count == 1
            ? enemies[0]
            : Owner.Player.RunState.Rng.CombatTargets.NextItem(enemies);
        await CreatureCmd.Damage(choiceContext, target, Amount, ValueProp.Unpowered, Owner, null, null);
    }
}
