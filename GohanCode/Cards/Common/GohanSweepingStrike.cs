using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace GohanMod.GohanCode.Cards.Common;

public class GohanSweepingStrike()
    : GohanDualCard(GohanBalance.SweepingStrikeCost, CardType.Attack, CardRarity.Common, TargetType.AllEnemies)
{
    private const string TimidDamageKey = "TimidDamage";
    private const string TimidWeakKey = "TimidWeak";
    private const string AwakenedDamageKey = "AwakenedDamage";
    private const string AwakenedVulnerableKey = "AwakenedVulnerable";

    protected override string ArtName => "gohan_sweeping_strike";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(TimidDamageKey, GohanBalance.SweepingStrikeTimidDamage, ValueProp.Move),
        new PowerVar<WeakPower>(TimidWeakKey, GohanBalance.SweepingStrikeTimidWeak),
        new DamageVar(AwakenedDamageKey, GohanBalance.SweepingStrikeAwakenedDamage, ValueProp.Move),
        new PowerVar<VulnerablePower>(AwakenedVulnerableKey, GohanBalance.SweepingStrikeAwakenedVulnerable),
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        HoverTipFactory.FromPower<WeakPower>(),
        HoverTipFactory.FromPower<VulnerablePower>(),
    ];

    protected override Task OnPlayTimid(PlayerChoiceContext choiceContext, CardPlay cardPlay) =>
        SweepAsync(
            choiceContext,
            cardPlay,
            DynamicVars[TimidDamageKey].BaseValue,
            DynamicVars[TimidWeakKey].BaseValue,
            weak: true);

    protected override Task OnPlayAwakened(PlayerChoiceContext choiceContext, CardPlay cardPlay) =>
        SweepAsync(
            choiceContext,
            cardPlay,
            DynamicVars[AwakenedDamageKey].BaseValue,
            DynamicVars[AwakenedVulnerableKey].BaseValue,
            weak: false);

    private async Task SweepAsync(
        PlayerChoiceContext choiceContext,
        CardPlay cardPlay,
        decimal damage,
        decimal debuff,
        bool weak)
    {
        var combatState = CombatState;
        if (combatState == null)
        {
            return;
        }

        await DamageCmd.Attack(damage)
            .FromCard(this, cardPlay)
            .TargetingAllOpponents(combatState)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);

        if (!CombatManager.Instance.IsInProgress || CombatState == null)
        {
            return;
        }

        var enemies = CombatState.HittableEnemies.Where(static e => e.IsAlive).ToList();
        if (enemies.Count > 0)
        {
            // 懦弱面压制（虚弱）、觉醒面破防（易伤）。
            if (weak)
            {
                await PowerCmd.Apply<WeakPower>(choiceContext, enemies, debuff, Owner.Creature, this);
            }
            else
            {
                await PowerCmd.Apply<VulnerablePower>(choiceContext, enemies, debuff, Owner.Creature, this);
            }
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars[TimidDamageKey].UpgradeValueBy(GohanBalance.SweepingStrikeTimidDamageUpgrade);
        DynamicVars[AwakenedDamageKey].UpgradeValueBy(GohanBalance.SweepingStrikeAwakenedDamageUpgrade);
    }
}
