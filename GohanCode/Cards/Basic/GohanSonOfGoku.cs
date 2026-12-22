using BaseLib.Utils;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace GohanMod.GohanCode.Cards.Basic;

public class GohanSonOfGoku()
    : GohanDualCard(
        GohanBalance.SonOfGokuCost,
        CardType.Skill,
        CardRarity.Basic,
        timidTarget: TargetType.AnyEnemy,
        awakenedTarget: TargetType.AllEnemies)
{
    protected override string ArtName => "gohan_son_of_goku";
    public override bool GainsBlock => true;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new BlockVar(GohanBalance.SonOfGokuTimidBlock, ValueProp.Move),
        new PowerVar<WeakPower>(GohanBalance.SonOfGokuTimidWeak),
        new DamageVar(GohanBalance.SonOfGokuAwakenedDamage, ValueProp.Move),
        new PowerVar<VulnerablePower>(GohanBalance.SonOfGokuAwakenedVulnerable),
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        HoverTipFactory.FromPower<WeakPower>(),
        HoverTipFactory.FromPower<VulnerablePower>(),
    ];

    protected override async Task OnPlayTimid(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CommonActions.CardBlock(this, cardPlay);
        if (!CombatManager.Instance.IsInProgress)
        {
            return;
        }

        var target = ResolveSingleEnemyTarget(cardPlay.Target);
        if (target != null)
        {
            await PowerCmd.Apply<WeakPower>(
                choiceContext,
                target,
                DynamicVars["WeakPower"].BaseValue,
                Owner.Creature,
                this);
        }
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
            .Execute(choiceContext);

        if (!CombatManager.Instance.IsInProgress || CombatState == null)
        {
            return;
        }

        var enemies = CombatState.HittableEnemies.Where(e => e.IsAlive).ToList();
        if (enemies.Count > 0)
        {
            await PowerCmd.Apply<VulnerablePower>(
                choiceContext,
                enemies,
                DynamicVars["VulnerablePower"].BaseValue,
                Owner.Creature,
                this);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(GohanBalance.SonOfGokuTimidBlockUpgrade);
        DynamicVars["WeakPower"].UpgradeValueBy(GohanBalance.SonOfGokuTimidWeakUpgrade);
        DynamicVars.Damage.UpgradeValueBy(GohanBalance.SonOfGokuAwakenedDamageUpgrade);
        DynamicVars["VulnerablePower"].UpgradeValueBy(GohanBalance.SonOfGokuAwakenedVulnerableUpgrade);
    }
}
