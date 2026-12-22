using GohanMod.GohanCode.Potential;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace GohanMod.GohanCode.Cards.Rare;

public class GohanFatherSonKamehameha()
    : GohanDualCard(
        GohanBalance.FatherSonKamehamehaCost,
        CardType.Attack,
        CardRarity.Rare,
        timidTarget: TargetType.Self,
        awakenedTarget: TargetType.AllEnemies)
{
    private const string PotentialKey = "Potential";

    protected override string ArtName => "gohan_father_son_kamehameha";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new PowerVar<PotentialPower>(PotentialKey, GohanBalance.FatherSonKamehamehaTimidPotential),
        new DamageVar(GohanBalance.FatherSonKamehamehaDamage, ValueProp.Move),
    ];

    protected override async Task OnPlayTimid(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PotentialPower.AddAsync(choiceContext, Owner.Creature, DynamicVars[PotentialKey].IntValue, this);
    }

    protected override async Task OnPlayAwakened(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var combatState = CombatState;
        if (combatState == null)
        {
            return;
        }

        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .FromCard(this, cardPlay)
            .TargetingAllOpponents(combatState)
            .WithHitFx("vfx/vfx_attack_blunt")
            .Execute(choiceContext);
    }

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(GohanBalance.FatherSonKamehamehaUpgradeCost - GohanBalance.FatherSonKamehamehaCost);
    }
}
