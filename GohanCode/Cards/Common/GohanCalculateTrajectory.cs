using GohanMod.GohanCode.Future;
using GohanMod.GohanCode.Growth;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace GohanMod.GohanCode.Cards.Common;

public class GohanCalculateTrajectory()
    : GohanDualCard(
        GohanBalance.CalculateTrajectoryCost,
        CardType.Attack,
        CardRarity.Common,
        timidTarget: TargetType.Self,
        awakenedTarget: TargetType.AnyEnemy)
{
    private const string TimidCounterKey = "TimidCounter";
    private const string AwakenedDamageKey = "AwakenedDamage";

    protected override string ArtName => "gohan_calculate_trajectory";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new GohanScalingVar(
            TimidCounterKey,
            GohanBalance.CalculateTrajectoryTimidCounter,
            static card => GohanGrowth.GetStudy(card.Owner) / GohanBalance.CalculateTrajectoryStudyDivisor),
        new GohanScalingDamageVar(
            AwakenedDamageKey,
            GohanBalance.CalculateTrajectoryAwakenedDamage,
            ValueProp.Move | ValueProp.Unblockable,
            static card => GohanGrowth.GetTrainScalingBonus(card.Owner)),
    ];

    protected override async Task OnPlayTimid(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var counter = ((GohanScalingVar)DynamicVars[TimidCounterKey]).Calculate(this);
        await PowerCmd.Apply<FlameBarrierPower>(
            choiceContext,
            Owner.Creature,
            counter,
            Owner.Creature,
            this);
    }

    protected override async Task OnPlayAwakened(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var target = ResolveSingleEnemyTarget(cardPlay.Target);
        if (target == null)
        {
            return;
        }

        var damage = ((GohanScalingDamageVar)DynamicVars[AwakenedDamageKey]).Calculate(this);
        await DamageCmd.Attack(damage)
            .FromCard(this, cardPlay)
            .Targeting(target)
            .WithUnblockable()
            .WithHitFx("vfx/vfx_attack_blunt")
            .Execute(choiceContext);
    }

    protected override void OnUpgrade()
    {
        DynamicVars[TimidCounterKey].UpgradeValueBy(GohanBalance.CalculateTrajectoryTimidCounterUpgrade);
        DynamicVars[AwakenedDamageKey].UpgradeValueBy(GohanBalance.CalculateTrajectoryAwakenedDamageUpgrade);
    }
}
