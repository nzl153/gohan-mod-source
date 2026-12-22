using GohanMod.GohanCode.Potential;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace GohanMod.GohanCode.Cards.Uncommon;

public class GohanFullRelease()
    : GohanCard(GohanBalance.FullReleaseCost, CardType.Attack, CardRarity.Uncommon, TargetType.AllEnemies)
{
    protected override string ArtName => "gohan_full_release";

    protected override bool ShouldGlowGoldInternal => PotentialPower.GetSpendable(Owner?.Creature) > 0;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CalculationBaseVar(0m),
        new ExtraDamageVar(GohanBalance.FullReleaseDamagePerPotential),
        new CalculatedDamageVar(ValueProp.Move).WithMultiplier(
            static (card, _) => PotentialPower.GetSpendable(card.Owner.Creature)),
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        HoverTipFactory.FromPower<PotentialPower>(),
    ];

    protected override void AddExtraArgsToDescription(LocString description)
    {
        var showPreview = CombatManager.Instance.IsInProgress
            && CombatState != null
            && IsMutable
            && Owner != null
            && PotentialPower.GetSpendable(Owner.Creature) > 0;
        description.Add("ShowPreview", showPreview ? 1 : 0);
        AddFutureDescriptionFlag(description);
    }

    protected override async Task OnPlayCard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var potential = PotentialPower.GetSpendable(Owner.Creature);
        if (potential <= 0)
        {
            return;
        }

        await DamageCmd.Attack(potential * DynamicVars.ExtraDamage.BaseValue)
            .FromCard(this, cardPlay)
            .TargetingAllOpponents(CombatState)
            .WithHitFx("vfx/vfx_attack_blunt")
            .Execute(choiceContext);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.ExtraDamage.UpgradeValueBy(GohanBalance.FullReleaseUpgradeDamagePerPotential - GohanBalance.FullReleaseDamagePerPotential);
    }
}
