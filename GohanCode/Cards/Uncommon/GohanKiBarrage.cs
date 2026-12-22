using GohanMod.GohanCode.Presentation;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace GohanMod.GohanCode.Cards.Uncommon;

public class GohanKiBarrage()
    : GohanCard(GohanBalance.KiBarrageCost, CardType.Attack, CardRarity.Uncommon, TargetType.RandomEnemy)
{
    protected override string ArtName => "gohan_ki_barrage";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(GohanBalance.KiBarrageDamage, ValueProp.Move),
        new RepeatVar(GohanBalance.KiBarrageHits),
    ];

    protected override async Task OnPlayCard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (CombatState is not { } combatState)
        {
            return;
        }

        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .WithHitCount(DynamicVars.Repeat.IntValue)
            .FromCard(this, cardPlay)
            .TargetingRandomOpponents(combatState)
            .WithHitVfxNode(GohanCombatPresentation.CreateKiVolleyHitVfx)
            .Execute(choiceContext);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(GohanBalance.KiBarrageUpgradeDamageBonus);
    }
}
