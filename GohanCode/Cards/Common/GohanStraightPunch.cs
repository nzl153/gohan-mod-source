using GohanMod.GohanCode.Cards.Status;
using GohanMod.GohanCode.Growth;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace GohanMod.GohanCode.Cards.Common;

public class GohanStraightPunch()
    : GohanCard(GohanBalance.StraightPunchCost, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    private const string FearCountKey = "FearCount";

    protected override string ArtName => "gohan_straight_punch";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CalculationBaseVar(GohanBalance.StraightPunchDamage),
        new ExtraDamageVar(GohanBalance.StraightPunchDamagePerTrainBonus),
        new CalculatedDamageVar(ValueProp.Move).WithMultiplier(
            static (card, _) => GohanGrowth.GetTrainScalingBonus(card.Owner)),
        new DynamicVar(FearCountKey, GohanBalance.StraightPunchFearCount),
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        HoverTipFactory.FromCard<GohanFear>(),
    ];

    protected override async Task OnPlayCard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Target != null)
        {
            await DamageCmd.Attack(DynamicVars.CalculatedDamage)
                .FromCard(this, cardPlay)
                .Targeting(cardPlay.Target)
                .WithHitFx("vfx/vfx_attack_slash")
                .Execute(choiceContext);
        }

        if (!Owner.Creature.IsAlive || !CombatManager.Instance.IsInProgress)
        {
            return;
        }

        await GohanFearHelper.AddFearAsync(Owner, PileType.Hand, DynamicVars[FearCountKey].IntValue);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.CalculationBase.UpgradeValueBy(GohanBalance.StraightPunchUpgradeDamageBonus);
    }
}
