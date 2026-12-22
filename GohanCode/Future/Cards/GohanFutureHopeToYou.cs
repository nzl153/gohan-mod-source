using GohanMod.GohanCode.Cards;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace GohanMod.GohanCode.Future.Cards;

/// <summary>进入最后的希望时发放。攻击保留正常攻击钩子，同时跳过敌人格挡。</summary>
public class GohanFutureHopeToYou()
    : GohanCard(GohanBalance.FutureHopeToYouCost, CardType.Attack, CardRarity.Token, TargetType.AllEnemies)
{
    protected override string ArtName => "gohan_future_hope_to_you";
    protected override string PlaceholderArtName => "gohan_burst_masenko";

    public override bool CanBeGeneratedInCombat => false;
    public override bool CanBeGeneratedByModifiers => false;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CalculationBaseVar(GohanBalance.FutureHopeToYouBaseDamage),
        new ExtraDamageVar(GohanBalance.FutureHopeToYouDamagePerResolve),
        new CalculatedDamageVar(ValueProp.Move | ValueProp.Unblockable).WithMultiplier(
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
            .WithUnblockable()
            .WithHitFx("vfx/vfx_attack_blunt")
            .Execute(choiceContext);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.CalculationBase.UpgradeValueBy(GohanBalance.FutureHopeToYouUpgradeDamageBonus);
    }
}
