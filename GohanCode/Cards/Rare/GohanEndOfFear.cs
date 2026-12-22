using GohanMod.GohanCode.Presentation;
using GohanMod.GohanCode.Cards.Status;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace GohanMod.GohanCode.Cards.Rare;

public class GohanEndOfFear()
    : GohanCard(GohanBalance.EndOfFearCost, CardType.Attack, CardRarity.Rare, TargetType.RandomEnemy)
{
    protected override string ArtName => "gohan_end_of_fear";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(GohanBalance.EndOfFearDamagePerFear, ValueProp.Move),
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        HoverTipFactory.FromCard<GohanFear>(),
    ];

    protected override async Task OnPlayCard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var count = await GohanFearHelper.ExhaustAllFearFromCombatPilesAsync(choiceContext, Owner);
        if (count <= 0 || CombatState is not { } combatState || !Owner.Creature.IsAlive)
        {
            return;
        }

        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .WithHitCount(count)
            .FromCard(this, cardPlay)
            .TargetingRandomOpponents(combatState)
            .WithHitFx("vfx/vfx_attack_blunt")
            .WithHitVfxNode(GohanCombatPresentation.CreateAfterimageHitVfx)
            .Execute(choiceContext);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(GohanBalance.EndOfFearUpgradePerFearBonus);
    }
}
