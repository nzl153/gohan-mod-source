using GohanMod.GohanCode.Growth;
using GohanMod.GohanCode.Powers;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace GohanMod.GohanCode.Cards.Rare;

public class GohanSpecialBeamCannon()
    : GohanCard(GohanBalance.SpecialBeamCannonCost, CardType.Attack, CardRarity.Rare, TargetType.AllEnemies)
{
    private const string CalculatedDamageKey = "CalculatedDamage";

    protected override string ArtName => "gohan_special_beam_cannon";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CalculationBaseVar(GohanBalance.SpecialBeamCannonDamage),
        new CalculationExtraVar(GohanBalance.SpecialBeamCannonDamagePerTrainBonus),
        new CalculatedVar(CalculatedDamageKey).WithMultiplier(
            static (card, _) => GohanGrowth.GetTrainScalingBonus(card.Owner)),
        new DynamicVar("PerHit", GohanBalance.SpecialBeamCannonDamagePerHit),
        new DynamicVar("StrengthMultiplier", GohanBalance.SpecialBeamCannonStrengthMultiplier),
    ];

    protected override async Task OnPlayCard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var damage = ((CalculatedVar)DynamicVars[CalculatedDamageKey]).Calculate(null);
        await PowerCmd.Apply<SpecialBeamCannonPower>(
            choiceContext,
            Owner.Creature,
            damage,
            Owner.Creature,
            this);

        if (CombatManager.Instance.IsInProgress)
        {
            PlayerCmd.EndTurn(Owner, canBackOut: false);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.CalculationBase.UpgradeValueBy(GohanBalance.SpecialBeamCannonUpgradeDamageBonus);
    }
}
