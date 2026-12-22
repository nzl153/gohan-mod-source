using GohanMod.GohanCode.Cards.Token;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace GohanMod.GohanCode.Cards.Uncommon;

public class GohanBraveCharge()
    : GohanCard(GohanBalance.BraveChargeCost, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override string ArtName => "gohan_weighted_training";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CalculationBaseVar(GohanBalance.BraveChargeDamage),
        new ExtraDamageVar(GohanBalance.BraveChargeDamagePerCourage),
        new CalculatedDamageVar(ValueProp.Move).WithMultiplier(static (card, _) => CountCouragePlayedThisCombat(card)),
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        HoverTipFactory.FromCard<GohanCourage>(),
    ];

    protected override async Task OnPlayCard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Target == null)
        {
            return;
        }

        await DamageCmd.Attack(DynamicVars.CalculatedDamage)
            .FromCard(this, cardPlay)
            .Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_blunt")
            .Execute(choiceContext);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.CalculationBase.UpgradeValueBy(GohanBalance.BraveChargeUpgradeDamageBonus);
        DynamicVars.ExtraDamage.UpgradeValueBy(GohanBalance.BraveChargeUpgradePerCourageBonus);
    }

    private static int CountCouragePlayedThisCombat(CardModel card)
    {
        var owner = card.Owner?.Creature;
        if (owner == null)
        {
            return 0;
        }

        return CombatManager.Instance.History.CardPlaysFinished.Count(e =>
            e.Actor == owner && e.CardPlay.Card is GohanCourage);
    }
}
