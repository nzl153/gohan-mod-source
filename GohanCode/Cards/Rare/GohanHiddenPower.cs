using GohanMod.GohanCode.Presentation;
using GohanMod.GohanCode.Potential;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace GohanMod.GohanCode.Cards.Rare;

public class GohanHiddenPower()
    : GohanCard(GohanBalance.HiddenPowerCost, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    private const string CalculatedHitsKey = "CalculatedHits";

    protected override string ArtName => "gohan_hidden_power";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(GohanBalance.HiddenPowerDamage, ValueProp.Move),
        new CalculationBaseVar(GohanBalance.HiddenPowerBaseHits),
        new CalculationExtraVar((decimal)GohanBalance.HiddenPowerHitsPerPotential),
        new CalculatedVar(CalculatedHitsKey).WithMultiplier(
            static (card, _) => PotentialPower.GetSpendable(card.Owner.Creature)),
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        HoverTipFactory.FromPower<PotentialPower>(),
    ];

    protected override void AddExtraArgsToDescription(LocString description) => AddFutureDescriptionFlag(description);

    protected override async Task OnPlayCard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Target == null)
        {
            return;
        }

        // 先打完再扣潜力：先扣会掉出超赛形态，伤害跟着变低。
        var potential = PotentialPower.GetSpendable(Owner.Creature);
        var hitCount = DynamicVars.CalculationBase.IntValue + potential * GohanBalance.HiddenPowerHitsPerPotential;
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .WithHitCount(hitCount)
            .FromCard(this, cardPlay)
            .Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_blunt")
            .WithHitVfxNode(GohanCombatPresentation.CreateAfterimageHitVfx)
            .Execute(choiceContext);
        await PotentialPower.SpendAsync(choiceContext, Owner.Creature, PotentialPower.GetSpendable(Owner.Creature), this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.CalculationBase.UpgradeValueBy(GohanBalance.HiddenPowerUpgradeBaseHitsBonus);
    }
}
