using GohanMod.GohanCode.Growth;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace GohanMod.GohanCode.Cards.Uncommon;

public class GohanAcademicProof()
    : GohanDualCard(GohanBalance.AcademicProofCost, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    private const string TimidDamageKey = "TimidDamage";
    private const string AwakenedDamageKey = "AwakenedDamage";

    protected override string ArtName => "gohan_academic_proof";
    protected override bool ExhaustsOnAwakenedPlay => true;
    public override bool CanBeGeneratedInCombat => false;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new GohanScalingDamageVar(
            TimidDamageKey,
            GohanBalance.AcademicProofTimidDamage,
            ValueProp.Move,
            static card => GohanGrowth.GetStudyScalingBonus(card.Owner)),
        new PowerVar<WeakPower>(GohanBalance.AcademicProofTimidWeak),
        new PowerVar<VulnerablePower>(GohanBalance.AcademicProofTimidVulnerable),
        new GohanScalingDamageVar(
            AwakenedDamageKey,
            GohanBalance.AcademicProofAwakenedDamage,
            ValueProp.Move,
            static card => GohanGrowth.GetTrainScalingBonus(card.Owner)),
        new MaxHpVar(GohanBalance.AcademicProofAwakenedFatalMaxHp),
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        HoverTipFactory.FromPower<WeakPower>(),
        HoverTipFactory.FromPower<VulnerablePower>(),
        HoverTipFactory.Static(StaticHoverTip.Fatal),
    ];

    protected override async Task OnPlayTimid(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var target = ResolveSingleEnemyTarget(cardPlay.Target);
        if (target == null)
        {
            return;
        }

        var damage = ((GohanScalingDamageVar)DynamicVars[TimidDamageKey]).Calculate(this);
        await DamageCmd.Attack(damage)
            .FromCard(this, cardPlay)
            .Targeting(target)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);

        if (!target.IsAlive || !Owner.Creature.IsAlive || !CombatManager.Instance.IsInProgress)
        {
            return;
        }

        await PowerCmd.Apply<WeakPower>(
            choiceContext,
            target,
            DynamicVars["WeakPower"].BaseValue,
            Owner.Creature,
            this);

        if (!target.IsAlive || !Owner.Creature.IsAlive || !CombatManager.Instance.IsInProgress)
        {
            return;
        }

        await PowerCmd.Apply<VulnerablePower>(
            choiceContext,
            target,
            DynamicVars["VulnerablePower"].BaseValue,
            Owner.Creature,
            this);
    }

    protected override async Task OnPlayAwakened(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var target = ResolveSingleEnemyTarget(cardPlay.Target);
        if (target == null)
        {
            return;
        }

        var shouldTriggerFatal = target.Powers.All(static p => p.ShouldOwnerDeathTriggerFatal());
        var damage = ((GohanScalingDamageVar)DynamicVars[AwakenedDamageKey]).Calculate(this);
        var attackCommand = await DamageCmd.Attack(damage)
            .FromCard(this, cardPlay)
            .Targeting(target)
            .WithHitFx("vfx/vfx_attack_blunt")
            .Execute(choiceContext);

        if (shouldTriggerFatal
            && Owner.Creature.IsAlive
            && attackCommand.Results.SelectMany(static r => r).Any(static r => r.WasTargetKilled))
        {
            await CreatureCmd.GainMaxHp(Owner.Creature, DynamicVars.MaxHp.IntValue);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars[TimidDamageKey].UpgradeValueBy(GohanBalance.AcademicProofTimidDamageUpgrade);
        DynamicVars["WeakPower"].UpgradeValueBy(GohanBalance.AcademicProofTimidWeakUpgrade);
        DynamicVars["VulnerablePower"].UpgradeValueBy(GohanBalance.AcademicProofTimidVulnerableUpgrade);
        DynamicVars[AwakenedDamageKey].UpgradeValueBy(GohanBalance.AcademicProofAwakenedDamageUpgrade);
    }
}
