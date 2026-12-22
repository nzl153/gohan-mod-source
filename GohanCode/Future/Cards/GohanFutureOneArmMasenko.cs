using GohanMod.GohanCode.Cards;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace GohanMod.GohanCode.Future.Cards;

public class GohanFutureOneArmMasenko()
    : GohanCard(GohanBalance.FutureOneArmMasenkoCost, CardType.Attack, CardRarity.Token, TargetType.AllEnemies)
{
    protected override string ArtName => "gohan_future_one_arm_masenko";
    protected override string PlaceholderArtName => "gohan_masenko";

    public override bool CanBeGeneratedInCombat => false;
    public override bool CanBeGeneratedByModifiers => false;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CalculationBaseVar(GohanBalance.FutureOneArmMasenkoBaseDamage),
        new ExtraDamageVar(GohanBalance.FutureOneArmMasenkoDamagePerResolve),
        new CalculatedDamageVar(ValueProp.Move).WithMultiplier(
            static (card, _) => ResolvePower.Get(card.Owner.Creature)),
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        HoverTipFactory.FromPower<ResolvePower>(),
    ];

    protected override async Task OnPlayCard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (CombatState == null)
        {
            return;
        }

        await DamageCmd.Attack(DynamicVars.CalculatedDamage)
            .FromCard(this, cardPlay)
            .TargetingAllOpponents(CombatState)
            .WithHitFx("vfx/vfx_attack_blunt")
            .Execute(choiceContext);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.CalculationBase.UpgradeValueBy(GohanBalance.FutureOneArmMasenkoUpgradeDamageBonus);
    }
}
