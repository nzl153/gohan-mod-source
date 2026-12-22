using GohanMod.GohanCode.Cards.Status;
using GohanMod.GohanCode.Presentation;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace GohanMod.GohanCode.Cards.Rare;

public class GohanBurstMasenko()
    : GohanDualCard(
        GohanBalance.BurstMasenkoCost,
        CardType.Attack,
        CardRarity.Rare,
        timidTarget: TargetType.AnyEnemy,
        awakenedTarget: TargetType.AllEnemies)
{
    private const string FearCountKey = "FearCount";

    protected override string ArtName => "gohan_burst_masenko";

    public override IEnumerable<CardKeyword> CanonicalKeywords =>
    [
        CardKeyword.Exhaust,
    ];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(GohanBalance.BurstMasenkoTimidDamage, ValueProp.Move),
        new DynamicVar(FearCountKey, GohanBalance.BurstMasenkoTimidFearCount),
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        HoverTipFactory.FromCard<GohanFear>(),
        HoverTipFactory.Static(StaticHoverTip.Stun),
    ];

    protected override async Task OnPlayTimid(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var target = ResolveSingleEnemyTarget(cardPlay.Target);
        if (target != null)
        {
            if (cardPlay.Target == null && !IsResolvingBothFaces)
            {
                GohanCombatPresentation.OnUntargetedMasenkoResolved(Owner.Creature, target);
            }

            await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
                .FromCard(this, cardPlay)
                .Targeting(target)
                .WithHitFx("vfx/vfx_attack_blunt")
                .Execute(choiceContext);
        }

        if (!Owner.Creature.IsAlive || !CombatManager.Instance.IsInProgress)
        {
            return;
        }

        await GohanFearHelper.AddFearAsync(Owner, PileType.Hand, DynamicVars[FearCountKey].IntValue);
    }

    protected override async Task OnPlayAwakened(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var enemies = CombatState?.HittableEnemies.Where(static e => e.IsAlive).ToList();
        if (enemies is not { Count: > 0 })
        {
            return;
        }

        // 等光柱冲天、闪光砸下来再击晕。
        await Cmd.Wait(GohanCombatPresentation.BurstAwakenedHitSeconds);
        foreach (var enemy in enemies)
        {
            if (enemy.IsAlive && CombatManager.Instance.IsInProgress)
            {
                await CreatureCmd.Stun(enemy);
            }
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(GohanBalance.BurstMasenkoTimidDamageUpgrade);
    }
}
