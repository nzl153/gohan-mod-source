using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

using GohanMod.GohanCode.Presentation;

namespace GohanMod.GohanCode.Powers;

/// <summary>
/// 魔贯光杀炮蓄力：下回合开始对全体存活敌人造成等量无视格挡的伤害，然后移除自身。
/// 设为独立实例（<see cref="PowerInstanceType.Instanced"/>），与复制打出天然兼容。
/// </summary>
public sealed class SpecialBeamCannonPower : CustomPowerModel
{
    public override PowerInstanceType InstanceType => PowerInstanceType.Instanced;
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override string CustomPackedIconPath => GohanAssets.PowerIcon("special_beam_cannon");
    public override string CustomBigIconPath => GohanAssets.PowerBigIcon("special_beam_cannon");

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("PerHit", GohanBalance.SpecialBeamCannonDamagePerHit),
        new DynamicVar("StrengthMultiplier", GohanBalance.SpecialBeamCannonStrengthMultiplier),
    ];

    internal int DamageBeforeVulnerable => Math.Max(0,
        Amount + Owner.GetPowerAmount<StrengthPower>() * GohanBalance.SpecialBeamCannonStrengthMultiplier);

    // 蓄力期间每挨 1 次打（掉血），这一炮 +5。
    public override async Task AfterDamageReceived(
        PlayerChoiceContext choiceContext,
        Creature target,
        DamageResult result,
        ValueProp props,
        Creature dealer,
        CardModel cardSource)
    {
        if (target != Owner || result.UnblockedDamage <= 0 || !Owner.IsAlive || !CombatManager.Instance.IsInProgress)
        {
            return;
        }

        Flash();
        await PowerCmd.ModifyAmount(choiceContext, this, GohanBalance.SpecialBeamCannonDamagePerHit, Owner, null);
    }

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player != Owner.Player)
        {
            return;
        }

        Flash();
        GohanCombatPresentation.OnBeamCannonFired(Owner);
        var damage = DamageBeforeVulnerable;
        var targets = CombatState?.HittableEnemies.Where(static e => e.IsAlive).ToList();
        if (targets is { Count: > 0 } && damage > 0)
        {
            await FireAtAll(choiceContext, Owner, targets, damage);
        }

        if (Owner.IsAlive && CombatManager.Instance.IsInProgress)
        {
            await PowerCmd.Remove(this);
        }
    }

    // 保留 Unpowered 让力量、虚弱照旧不生效，只单独乘目标身上的易伤。
    internal static async Task FireAtAll(PlayerChoiceContext choiceContext, Creature owner, IEnumerable<Creature> targets, decimal damage)
    {
        foreach (var group in targets.GroupBy(t => VulnerableMultiplier(t, owner)))
        {
            await CreatureCmd.Damage(
                choiceContext,
                group.ToList(),
                System.Math.Floor(damage * group.Key),
                ValueProp.Unblockable | ValueProp.Unpowered,
                owner,
                null,
                null);
        }
    }

    private static decimal VulnerableMultiplier(Creature target, Creature dealer) =>
        target.GetPower<VulnerablePower>()?.ModifyDamageMultiplicative(target, 1m, ValueProp.Move, dealer, null, null) ?? 1m;
}
