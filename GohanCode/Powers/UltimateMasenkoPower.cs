using BaseLib.Abstracts;
using GohanMod.GohanCode.Presentation;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.ValueProps;

namespace GohanMod.GohanCode.Powers;

/// <summary>
/// 终极魔闪光蓄力（复用魔贯光杀炮的延迟全体伤害写法）：
/// 下回合开始对全体存活敌人造成等量伤害，然后移除自身。独立实例，兼容复制打出。
/// </summary>
public sealed class UltimateMasenkoPower : CustomPowerModel
{
    public override PowerInstanceType InstanceType => PowerInstanceType.Instanced;
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override string CustomPackedIconPath =>
        GohanAssets.PowerIconOrFallback("ultimate_masenko", GohanAssets.PowerIcon("special_beam_cannon"));

    public override string CustomBigIconPath =>
        GohanAssets.PowerBigIconOrFallback("ultimate_masenko", GohanAssets.PowerBigIcon("special_beam_cannon"));

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player != Owner.Player)
        {
            return;
        }

        Flash();
        GohanCombatPresentation.OnUltimateMasenkoFired(Owner);
        var targets = CombatState?.HittableEnemies.Where(static e => e.IsAlive).ToList();
        if (targets is { Count: > 0 })
        {
            await SpecialBeamCannonPower.FireAtAll(choiceContext, Owner, targets, Amount);
        }

        if (Owner.IsAlive && CombatManager.Instance.IsInProgress)
        {
            await PowerCmd.Remove(this);
        }
    }
}
