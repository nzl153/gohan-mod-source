using GohanMod.GohanCode.Potential;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace GohanMod.GohanCode.Cards.Common;

public class GohanCornered()
    : GohanCard(GohanBalance.CorneredCost, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    private const string PotentialKey = "Potential";

    protected override string ArtName => "gohan_cornered";

    protected override bool ShouldGlowGoldInternal =>
        PotentialTrackerPower.HpLossCountSinceLastTurnEnd(Owner?.Creature) > 0;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CalculationBaseVar(GohanBalance.CorneredDamage),
        new ExtraDamageVar(GohanBalance.CorneredDamagePerHpLoss),
        new CalculatedDamageVar(ValueProp.Move).WithMultiplier(
            static (card, _) => PotentialTrackerPower.HpLossCountSinceLastTurnEnd(card.Owner?.Creature)),
        new PowerVar<PotentialPower>(PotentialKey, GohanBalance.CorneredPotentialGain),
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        HoverTipFactory.FromPower<PotentialPower>(),
    ];

    protected override async Task OnPlayCard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Target != null)
        {
            await DamageCmd.Attack(DynamicVars.CalculatedDamage)
                .FromCard(this, cardPlay)
                .Targeting(cardPlay.Target)
                .WithHitFx("vfx/vfx_attack_blunt")
                .Execute(choiceContext);
        }

        if (!Owner.Creature.IsAlive || !CombatManager.Instance.IsInProgress)
        {
            return;
        }

        // 攻击后再读次数，让这次攻击触发的反伤也能满足条件。
        if (PotentialTrackerPower.HpLossCountSinceLastTurnEnd(Owner.Creature) > 0)
        {
            await PotentialPower.AddAsync(choiceContext, Owner.Creature, DynamicVars[PotentialKey].IntValue, this);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.CalculationBase.UpgradeValueBy(GohanBalance.CorneredUpgradeDamageBonus);
        DynamicVars.ExtraDamage.UpgradeValueBy(GohanBalance.CorneredUpgradeDamagePerHpLossBonus);
    }
}
