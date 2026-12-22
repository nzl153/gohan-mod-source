#nullable enable
using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Ascension;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.ValueProps;

namespace GohanMod.GohanCode.Monsters.Act4;

public sealed class CellMax : CustomMonsterModel
{
    private const string VisualPath = "res://Gohan/Scenes/Monsters/cell_max.tscn";
    private const string SlamMove = "SLAM";
    private MoveState _aboutToBlow = null!;
    private int _interrupts;
    private bool _slamInterrupted;
    // 开战时按血量上限记下来；打空后血条会被改成无限，不能再现算
    private int _selfDestructDamage;

    private static int StompDamage => AscensionHelper.GetValueIfAscension(
        AscensionLevel.DeadlyEnemies, GohanBalance.CellMaxStompAscension, GohanBalance.CellMaxStomp);
    private static int SlamDamage => AscensionHelper.GetValueIfAscension(
        AscensionLevel.DeadlyEnemies, GohanBalance.CellMaxSlamAscension, GohanBalance.CellMaxSlam);
    private static int InterruptedSlamDamage => AscensionHelper.GetValueIfAscension(
        AscensionLevel.DeadlyEnemies, GohanBalance.CellMaxSlamInterruptedAscension, GohanBalance.CellMaxSlamInterrupted);

    private int Threshold => GohanBalance.CellMaxInterruptThreshold + _interrupts * GohanBalance.CellMaxInterruptThresholdStep;
    private bool Enraged => Creature.CurrentHp * GohanBalance.CellMaxEnrageHpDivisor < Creature.MaxHp;

    public override string CustomVisualPath => VisualPath;
    protected override string VisualsPath => VisualPath;
    public override int MinInitialHp => AscensionHelper.GetValueIfAscension(
        AscensionLevel.ToughEnemies, GohanBalance.CellMaxHpAscension, GohanBalance.CellMaxHp);
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;
    public override bool ShouldDisappearFromDoom => !Creature.HasPower<CellMaxSelfDestructPower>();

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var stomp = new MoveState("STOMP", _ => Attack("stomp", StompDamage), new SingleAttackIntent(() => AttackDamage(StompDamage)));
        var charge = new MoveState("CHARGE", Charge, new DefendIntent(), new CellMaxChargeIntent());
        var slam = new MoveState(SlamMove, _ => Attack("slam", CurrentSlamDamage), new SingleAttackIntent(() => AttackDamage(CurrentSlamDamage)));
        // 半血以后不再践踏，蓄力和砸地两拍一轮
        var afterSlam = new ConditionalBranchState("AFTER_SLAM");
        afterSlam.AddState(charge, () => Enraged);
        afterSlam.AddState(stomp, () => true);
        _aboutToBlow = new MoveState("ABOUT_TO_BLOW", AboutToBlow, new StunIntent()) { MustPerformOnceBeforeTransitioning = true };
        var explode = new MoveState("EXPLODE", Explode, new CellMaxSelfDestructIntent(() => _selfDestructDamage));
        stomp.FollowUpState = charge;
        charge.FollowUpState = slam;
        slam.FollowUpState = afterSlam;
        _aboutToBlow.FollowUpState = explode;
        explode.FollowUpState = explode;
        return new MonsterMoveStateMachine([stomp, charge, slam, afterSlam, _aboutToBlow, explode], stomp);
    }

    private int CurrentSlamDamage => _slamInterrupted ? InterruptedSlamDamage : SlamDamage;

    public override async Task BeforeCombatStart()
    {
        EnemyPresenter.Enter(Creature, 0.8f);
        _selfDestructDamage = Math.Max(1, Creature.MaxHp * GohanBalance.CellMaxSelfDestructPercent / 100);
        await PowerCmd.Apply<CellMaxSelfDestructPower>(new ThrowingPlayerChoiceContext(), Creature, _selfDestructDamage, Creature, null);
    }

    public override Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (target == Creature && result.UnblockedDamage > 0)
        {
            EnemyPresenter.Hurt(Creature);
        }
        return Task.CompletedTask;
    }

    public override async Task AfterDamageReceivedLate(PlayerChoiceContext choiceContext, Creature target, DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (target != Creature || !Creature.IsAlive || _slamInterrupted)
        {
            return;
        }

        // 打断只计实际掉血，打在格挡上的不算。
        int unblocked = result.UnblockedDamage + result.OverkillDamage;
        if (unblocked > 0 && Creature.GetPower<CellMaxExposedPower>() is { } exposed)
        {
            int dealt = exposed.Damage + unblocked;
            exposed.SetProgress(dealt, Threshold);
            if (dealt >= Threshold && NextMove.Id == SlamMove)
            {
                _slamInterrupted = true;
                _interrupts++;
                EnemyPresenter.CellStaggered(Creature);
                if (Creature.GetCreatureNode() is { } node)
                {
                    await node.RefreshIntents();
                }
            }
        }
    }

    public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side == CombatSide.Player && Creature.IsAlive && Creature.HasPower<CellMaxExposedPower>())
        {
            await PowerCmd.Remove<CellMaxExposedPower>(Creature);
        }
    }

    public override Task AfterCurrentHpChanged(Creature creature, decimal delta)
    {
        if (creature == Creature && creature.IsAlive
            && (creature.CurrentHp * GohanBalance.CellMaxEnrageHpDivisor < creature.MaxHp)
                != ((creature.CurrentHp - delta) * GohanBalance.CellMaxEnrageHpDivisor < creature.MaxHp)
            && creature.GetCreatureNode() is { } node)
        {
            return node.RefreshIntents();
        }
        return Task.CompletedTask;
    }

    private int AttackDamage(int damage) => Enraged
        ? damage * GohanBalance.CellMaxEnrageDamageNumerator / GohanBalance.CellMaxEnrageDamageDenominator
        : damage;

    private async Task Attack(string pose, int damage)
    {
        EnemyPresenter.Pose(Creature, "CellMax", pose, "stand", 1f);
        if (pose == "slam")
        {
            EnemyPresenter.CellSlam(Creature);
        }
        else
        {
            EnemyPresenter.CellStomp(Creature);
        }
        await Cmd.Wait(pose == "slam" ? 0.4f : 0.34f);
        await DamageCmd.Attack(AttackDamage(damage)).FromMonster(this).WithNoAttackerAnim()
            .WithHitFx("vfx/vfx_attack_blunt").Execute(null);
        if (pose == "slam")
        {
            _slamInterrupted = false;
        }
    }

    private async Task Charge(IReadOnlyList<Creature> _)
    {
        EnemyPresenter.SetPose(Creature, "CellMax", "charge");
        EnemyPresenter.CellCharge(Creature);
        // 每被打断一次，护甲就碎一块。
        int block = Math.Max(0, GohanBalance.CellMaxChargeBlock - _interrupts * GohanBalance.CellMaxChargeBlockLossPerInterrupt);
        if (block > 0)
        {
            await CreatureCmd.GainBlock(Creature, block, ValueProp.Move, null);
        }
        await PowerCmd.Apply<CellMaxExposedPower>(new ThrowingPlayerChoiceContext(), Creature, 1, Creature, null);
        Creature.GetPower<CellMaxExposedPower>()?.SetProgress(0, Threshold);
    }

    // 血量打空时由 CellMaxSelfDestructPower 调用：不倒下，血条变无限，下回合准备、再下回合自爆
    internal async Task TriggerAboutToBlow()
    {
        await CreatureCmd.SetMaxAndCurrentHp(Creature, 999999999m);
        Creature.HpDisplay = HpDisplay.InfiniteWithoutNumbers;
        if (Creature.HasPower<CellMaxExposedPower>())
        {
            await PowerCmd.Remove<CellMaxExposedPower>(Creature);
        }
        EnemyPresenter.CellAboutToBlow(Creature);
        SetMoveImmediate(_aboutToBlow, forceTransition: true);
    }

    private async Task AboutToBlow(IReadOnlyList<Creature> _)
    {
        await PowerCmd.Remove<CellMaxSelfDestructPower>(Creature);
        EnemyPresenter.CellAboutToBlow(Creature);
        await Cmd.Wait(0.6f);
    }

    private async Task Explode(IReadOnlyList<Creature> _)
    {
        EnemyPresenter.CellExplode(Creature);
        await Cmd.Wait(0.35f);
        await DamageCmd.Attack(_selfDestructDamage).FromMonster(this).WithNoAttackerAnim()
            .WithHitFx("vfx/vfx_attack_blunt").Execute(null);
        await CreatureCmd.Kill(Creature);
    }
}

internal sealed class CellMaxChargeIntent : BuffIntent
{
    protected override LocString GetIntentDescription(IEnumerable<Creature> targets, Creature owner) =>
        new("monsters", "GOHANMOD-CELL_MAX.moves.CHARGE.description");
}

internal sealed class CellMaxSelfDestructIntent(Func<decimal> damage) : DeathBlowIntent(damage)
{
    public override int GetTotalDamage(IEnumerable<Creature> targets, Creature owner)
    {
        var damage = DamageCalc!();
        var me = LocalContext.GetMe(owner.CombatState);
        if (me != null)
        {
            damage = Hook.ModifyDamage(me.RunState, me.Creature.CombatState, me.Creature, owner,
                damage, ValueProp.Move, null, null,
                ModifyDamageHookType.All, CardPreviewMode.None, out _);
        }
        return Math.Max(0, (int)damage);
    }

    // 原版悬浮说明直接调用非虚的 GetSingleDamage，会把自爆当作普通攻击。
    protected override LocString GetIntentDescription(IEnumerable<Creature> targets, Creature owner)
    {
        var description = new LocString(_locTable, IntentPrefix + ".description");
        description.Add("IsMultiplayer", owner.CombatState?.RunState.Players.Count > 1);
        description.Add("Damage", GetTotalDamage(targets, owner));
        description.Add("Repeat", Repeats);
        return description;
    }
}
