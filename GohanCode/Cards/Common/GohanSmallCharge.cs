using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace GohanMod.GohanCode.Cards.Common;

public class GohanSmallCharge()
    : GohanDualCard(GohanBalance.SmallChargeCost, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    private const string TimidDamageKey = "TimidDamage";
    private const string AwakenedDamageKey = "AwakenedDamage";

    protected override string ArtName => "gohan_small_charge";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(TimidDamageKey, GohanBalance.SmallChargeTimidDamage, ValueProp.Move),
        new CardsVar(GohanBalance.SmallChargeTimidDraw),
        new DamageVar(AwakenedDamageKey, GohanBalance.SmallChargeAwakenedDamage, ValueProp.Move),
        new HpLossVar(GohanBalance.SmallChargeAwakenedHpLoss),
    ];

    protected override async Task OnPlayTimid(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var target = ResolveSingleEnemyTarget(cardPlay.Target);
        if (target != null)
        {
            await DamageCmd.Attack(DynamicVars[TimidDamageKey].BaseValue)
                .FromCard(this, cardPlay)
                .Targeting(target)
                .WithHitFx("vfx/vfx_attack_slash")
                .Execute(choiceContext);
        }

        if (!Owner.Creature.IsAlive || !CombatManager.Instance.IsInProgress)
        {
            return;
        }

        await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, Owner);
    }

    protected override async Task OnPlayAwakened(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.Damage(
            choiceContext,
            Owner.Creature,
            DynamicVars.HpLoss.BaseValue,
            ValueProp.Unblockable | ValueProp.Unpowered | ValueProp.Move,
            this,
            cardPlay);

        var target = ResolveSingleEnemyTarget(cardPlay.Target);
        if (target == null || !Owner.Creature.IsAlive || !CombatManager.Instance.IsInProgress)
        {
            return;
        }

        await DamageCmd.Attack(DynamicVars[AwakenedDamageKey].BaseValue)
            .FromCard(this, cardPlay)
            .Targeting(target)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);
    }

    protected override void OnUpgrade()
    {
        DynamicVars[TimidDamageKey].UpgradeValueBy(GohanBalance.SmallChargeTimidDamageUpgrade);
        DynamicVars[AwakenedDamageKey].UpgradeValueBy(GohanBalance.SmallChargeAwakenedDamageUpgrade);
    }
}
