#nullable enable
using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Ascension;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.ValueProps;

namespace GohanMod.GohanCode.Monsters;

public sealed class Dabura : CustomMonsterModel
{
    private const string VisualPath = "res://Gohan/Scenes/Monsters/dabura.tscn";

    private static int SpitDamage => AscensionHelper.GetValueIfAscension(
        AscensionLevel.DeadlyEnemies, GohanBalance.DaburaSpitAscension, GohanBalance.DaburaSpit);
    private static int SwordDamage => AscensionHelper.GetValueIfAscension(
        AscensionLevel.DeadlyEnemies, GohanBalance.DaburaSwordAscension, GohanBalance.DaburaSword);
    private static int PowerDamage => AscensionHelper.GetValueIfAscension(
        AscensionLevel.DeadlyEnemies, GohanBalance.DaburaPowerAscension, GohanBalance.DaburaPower);
    private static int StrengthGain => AscensionHelper.GetValueIfAscension(
        AscensionLevel.DeadlyEnemies, GohanBalance.DaburaStrengthAscension, GohanBalance.DaburaStrength);
    private static int FlameDamage => AscensionHelper.GetValueIfAscension(
        AscensionLevel.DeadlyEnemies, GohanBalance.DaburaFlameAscension, GohanBalance.DaburaFlame);

    public override string CustomVisualPath => VisualPath;
    protected override string VisualsPath => VisualPath;
    public override int MinInitialHp => AscensionHelper.GetValueIfAscension(
        AscensionLevel.ToughEnemies, GohanBalance.DaburaHpAscension, GohanBalance.DaburaHp);
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    public override Task BeforeCombatStart()
    {
        EnemyPresenter.DaburaEnter(Creature);
        return Task.CompletedTask;
    }

    public override Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (target == Creature && result.UnblockedDamage > 0)
        {
            EnemyPresenter.Hurt(Creature);
        }
        return Task.CompletedTask;
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        // 第 1 回合石化之唾；之后 3 招一轮，同时第 2、4、6…（偶数）回合顺带补一口口水（层数到上限后不再加），
        // 最小公倍数为 6 回合，正好展开为固定 6 状态循环。
        var spit = new MoveState("SPIT", Spit, new SingleAttackIntent(SpitDamage), new DebuffIntent());
        var sword = new MoveState("SWORD", targets => Sword(targets, withSpit: false), new SingleAttackIntent(SwordDamage));
        var powerSpit = new MoveState("POWER_SPIT", targets => PowerUp(targets, withSpit: true),
            new SingleAttackIntent(PowerDamage), new BuffIntent(), new DebuffIntent());
        var flame = new MoveState("FLAME", targets => DarkFlame(targets, withSpit: false),
            new MultiAttackIntent(FlameDamage, GohanBalance.DaburaFlameBaseHits));
        var swordSpit = new MoveState("SWORD_SPIT", targets => Sword(targets, withSpit: true),
            new SingleAttackIntent(SwordDamage), new DebuffIntent());
        var power = new MoveState("POWER", targets => PowerUp(targets, withSpit: false),
            new SingleAttackIntent(PowerDamage), new BuffIntent());
        var flameSpit = new MoveState("FLAME_SPIT", targets => DarkFlame(targets, withSpit: true),
            new MultiAttackIntent(FlameDamage, GohanBalance.DaburaFlameBaseHits), new DebuffIntent());

        spit.FollowUpState = swordSpit;
        swordSpit.FollowUpState = power;
        power.FollowUpState = flameSpit;
        flameSpit.FollowUpState = sword;
        sword.FollowUpState = powerSpit;
        powerSpit.FollowUpState = flame;
        flame.FollowUpState = swordSpit;

        return new MonsterMoveStateMachine([spit, sword, powerSpit, flame, swordSpit, power, flameSpit], spit);
    }

    private async Task Spit(IReadOnlyList<Creature> targets)
    {
        EnemyPresenter.Pose(Creature, "Dabura", "spit", "stand", 0.9f);
        EnemyPresenter.DaburaSpit(Creature);
        await Cmd.Wait(0.34f);
        await DamageCmd.Attack(SpitDamage).FromMonster(this)
            .WithNoAttackerAnim().WithHitFx("vfx/vfx_attack_blunt").Execute(null);
        if (Creature.IsAlive)
        {
            await ApplyPetrification(targets);
        }
    }

    private async Task Sword(IReadOnlyList<Creature> targets, bool withSpit)
    {
        EnemyPresenter.Pose(Creature, "Dabura", "sword", "stand", 0.8f);
        EnemyPresenter.DaburaSword(Creature);
        await Cmd.Wait(0.14f);
        await DamageCmd.Attack(SwordDamage).FromMonster(this)
            .WithNoAttackerAnim().WithHitFx("vfx/vfx_attack_slash").Execute(null);
        if (withSpit && Creature.IsAlive)
        {
            await ExtraSpit(targets);
        }
    }

    private async Task PowerUp(IReadOnlyList<Creature> targets, bool withSpit)
    {
        EnemyPresenter.Pose(Creature, "Dabura", "power", "stand", 1.1f);
        EnemyPresenter.DaburaPower(Creature);
        await Cmd.Wait(0.24f);
        // 先打再加力量，避免实际伤害高于意图显示的数值。
        await DamageCmd.Attack(PowerDamage).FromMonster(this)
            .WithNoAttackerAnim().WithHitFx("vfx/vfx_attack_blunt").Execute(null);
        if (Creature.IsAlive)
        {
            await PowerCmd.Apply<StrengthPower>(new ThrowingPlayerChoiceContext(), Creature, StrengthGain, Creature, null);
        }
        if (withSpit && Creature.IsAlive)
        {
            await ExtraSpit(targets);
        }
    }

    private async Task DarkFlame(IReadOnlyList<Creature> targets, bool withSpit)
    {
        const int hits = GohanBalance.DaburaFlameBaseHits;
        EnemyPresenter.Pose(Creature, "Dabura", "spit", "stand", 0.95f);
        EnemyPresenter.DaburaFlame(Creature, hits);
        await Cmd.Wait(0.22f);
        await DamageCmd.Attack(FlameDamage).WithHitCount(hits).FromMonster(this)
            .WithNoAttackerAnim().WithHitFx("vfx/vfx_attack_blunt").Execute(null);
        if (withSpit && Creature.IsAlive)
        {
            await ExtraSpit(targets);
        }
    }

    private async Task ExtraSpit(IReadOnlyList<Creature> targets)
    {
        var living = Petrifiable(targets);
        if (living.Count == 0)
        {
            return;
        }

        EnemyPresenter.Pose(Creature, "Dabura", "spit", "stand", 0.7f);
        EnemyPresenter.DaburaSpit(Creature);
        await Cmd.Wait(0.32f);
        await PowerCmd.Apply<PetrificationPower>(new ThrowingPlayerChoiceContext(), living, GohanBalance.DaburaPetrificationStacks, Creature, null);
    }

    private Task ApplyPetrification(IReadOnlyList<Creature> targets)
    {
        var living = Petrifiable(targets);
        return living.Count > 0
            ? PowerCmd.Apply<PetrificationPower>(new ThrowingPlayerChoiceContext(), living, GohanBalance.DaburaPetrificationStacks, Creature, null)
            : Task.CompletedTask;
    }

    private static List<Creature> Petrifiable(IReadOnlyList<Creature> targets) =>
        targets.Where(static target => target.IsAlive
            && (target.GetPower<PetrificationPower>()?.Amount ?? 0) < GohanBalance.DaburaPetrificationMaxStacks).ToList();
}
