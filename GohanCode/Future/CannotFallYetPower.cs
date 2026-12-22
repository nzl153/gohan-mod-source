using GohanMod.GohanCode.Potential;
using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace GohanMod.GohanCode.Future;

/// <summary>
/// 能力「还不能倒下」：本场第一次受到致命伤害时，拦截死亡、生命变为 1 并获得等于决意层数的格挡，随后移除自身。
/// 使用 ShouldDie 优先级（早于蜥蜴尾巴的 ShouldDieLate），避免先消耗玩家的永久保命遗物。
/// </summary>
public sealed class CannotFallYetPower : CustomPowerModel
{
    private const string SurviveHpKey = "SurviveHp";
    private bool _triggered;

    public override PowerInstanceType InstanceType => PowerInstanceType.None;
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;

    public override string CustomPackedIconPath =>
        GohanAssets.PowerIconOrFallback("cannot_fall_yet", GohanAssets.PowerIcon("unyielding"));

    public override string CustomBigIconPath =>
        GohanAssets.PowerBigIconOrFallback("cannot_fall_yet", GohanAssets.PowerBigIcon("unyielding"));

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar(SurviveHpKey, GohanBalance.FutureCannotFallYetSurviveHp),
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromPower<ResolvePower>(),
        HoverTipFactory.Static(StaticHoverTip.Block),
    ];

    public override bool ShouldDie(Creature creature) =>
        creature != Owner || _triggered || PotentialTrackerPower.HasUsedCannotFallYet(Owner);

    public override async Task AfterPreventingDeath(Creature creature)
    {
        if (creature != Owner || _triggered || PotentialTrackerPower.HasUsedCannotFallYet(Owner))
        {
            return;
        }

        _triggered = true;
        PotentialTrackerPower.MarkCannotFallYetUsed(Owner);
        Flash();

        // SetCurrentHp 会同步触发 AfterCurrentHpChanged(+1)，让阶段能力先把本次致命掉血的 +1 决意补上。
        await CreatureCmd.SetCurrentHp(creature, GohanBalance.FutureCannotFallYetSurviveHp);
        if (creature.IsAlive && CombatManager.Instance.IsInProgress)
        {
            var block = ResolvePower.Get(creature);
            if (block > 0)
            {
                await CreatureCmd.GainBlock(creature, block, ValueProp.Unpowered, null);
            }
        }

        await PowerCmd.Remove(this);
    }
}
