#nullable enable
using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using MegaCrit.Sts2.Core.Entities.Ascension;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;

namespace GohanMod.GohanCode.Monsters;

/// <summary>
/// 小沙鲁：三只按中→左→右轮流「模仿」。轮到的那只看全队本回合手打的攻击牌和技能牌：
/// 攻击多就改连踢 3 段，技能多就停手给兄弟们加格挡，一样多照原招。剩一只时不再模仿。
/// </summary>
public sealed class CellJr : CustomMonsterModel
{
    private const string VisualPath = "res://Gohan/Scenes/Monsters/cell_jr.tscn";
    private static readonly string[] MimicOrder = [CellJrElite.BlastOpeningSlot, "first", "third"];

    private MoveState _kick = null!;
    private MoveState _blast = null!;
    private MoveState _mimicKick = null!;
    private MoveState _mimicGuard = null!;
    private bool _isMimic;
    private MoveState? _baseMove;
    private int _attacks;
    private int _skills;

    private static int KickDamage => AscensionHelper.GetValueIfAscension(
        AscensionLevel.DeadlyEnemies, GohanBalance.CellJrKickAscension, GohanBalance.CellJrKick);
    private const int KickHits = GohanBalance.CellJrKickHits;
    private static int BlastDamage => AscensionHelper.GetValueIfAscension(
        AscensionLevel.DeadlyEnemies, GohanBalance.CellJrBlastAscension, GohanBalance.CellJrBlast);

    public override string CustomVisualPath => VisualPath;
    protected override string VisualsPath => VisualPath;
    public override int MinInitialHp => AscensionHelper.GetValueIfAscension(
        AscensionLevel.ToughEnemies, GohanBalance.CellJrHpAscension, GohanBalance.CellJrHp);
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var kick = new MoveState("KICK", _ => Attack("kick", KickDamage, KickHits),
            new MultiAttackIntent(KickDamage, KickHits));
        var blast = new MoveState("BLAST", _ => Attack("blast", BlastDamage, 1),
            new SingleAttackIntent(BlastDamage));
        _mimicKick = new MoveState("MIMIC_KICK", _ => Attack("kick", KickDamage, GohanBalance.CellJrMimicKickHits),
            new MultiAttackIntent(KickDamage, GohanBalance.CellJrMimicKickHits));
        _mimicGuard = new MoveState("MIMIC_GUARD", _ => Guard(), new DefendIntent());
        kick.FollowUpState = blast;
        blast.FollowUpState = kick;
        _kick = kick;
        _blast = blast;

        var start = new ConditionalBranchState("INIT_MOVE");
        start.AddState(blast, () => Creature.SlotName == CellJrElite.BlastOpeningSlot);
        start.AddState(kick, () => Creature.SlotName != CellJrElite.BlastOpeningSlot);
        return new MonsterMoveStateMachine([kick, blast, _mimicKick, _mimicGuard], start);
    }

    public override async Task BeforeSideTurnStart(PlayerChoiceContext choiceContext, CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (side != CombatSide.Player)
        {
            return;
        }

        _attacks = 0;
        _skills = 0;
        _isMimic = false;
        _baseMove = null;
        if (Creature.HasPower<CellJrMimicPower>())
        {
            await PowerCmd.Remove<CellJrMimicPower>(Creature);
        }

        if (Creature.IsAlive && CurrentMimic(combatState) == Creature)
        {
            _isMimic = true;
            await PowerCmd.Apply<CellJrMimicPower>(choiceContext, Creature, 1, Creature, null);
        }
    }

    public override Task AfterCardPlayedLate(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (!_isMimic || !Creature.IsAlive || CombatState?.CurrentSide != CombatSide.Player
            || cardPlay.IsAutoPlay || !cardPlay.IsFirstInSeries)
        {
            return Task.CompletedTask;
        }

        // 本回合的招式在玩家回合开始后才掷出，所以等第一张牌时再记原招。
        // 被击晕等外部状态接管时不模仿，免得把击晕顶掉。
        _baseMove ??= NextMove;
        if ((_baseMove != _kick && _baseMove != _blast)
            || (NextMove != _baseMove && NextMove != _mimicKick && NextMove != _mimicGuard))
        {
            return Task.CompletedTask;
        }

        switch (cardPlay.Card.Type)
        {
            case CardType.Attack: _attacks++; break;
            case CardType.Skill: _skills++; break;
            default: return Task.CompletedTask;
        }

        var wanted = _attacks > _skills ? _mimicKick : _skills > _attacks ? _mimicGuard : _baseMove;
        if (wanted != NextMove)
        {
            // 模仿招打完接回原本的下一招，节拍不乱。
            _mimicKick.FollowUpState = _baseMove.FollowUpState;
            _mimicGuard.FollowUpState = _baseMove.FollowUpState;
            SetMoveImmediate(wanted, forceTransition: true);
        }
        return Task.CompletedTask;
    }

    public override async Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature,
#if STS2_V113
        CardModel? source,
#endif
        bool wasRemovalPrevented, float deathAnimLength)
    {
        // 回合中途兄弟死得只剩自己，就不再模仿，换过的招也还回去。
        if (!_isMimic || wasRemovalPrevented || creature == Creature || creature.Monster is not CellJr || !Creature.IsAlive
            || CombatState.Enemies.Count(static e => e.IsAlive && e.Monster is CellJr) > 1)
        {
            return;
        }

        _isMimic = false;
        await PowerCmd.Remove<CellJrMimicPower>(Creature);
        if (_baseMove != null && (NextMove == _mimicKick || NextMove == _mimicGuard))
        {
            SetMoveImmediate(_baseMove, forceTransition: true);
        }
    }

    // 按回合数在中→左→右里轮，轮到的死了就往后顺延；只剩一只时没人模仿。
    private static Creature? CurrentMimic(ICombatState combatState)
    {
        var living = combatState.Enemies.Where(static e => e.IsAlive && e.Monster is CellJr).ToList();
        if (living.Count <= 1)
        {
            return null;
        }

        int start = (combatState.RoundNumber - 1) % MimicOrder.Length;
        for (int i = 0; i < MimicOrder.Length; i++)
        {
            var slot = MimicOrder[(start + i) % MimicOrder.Length];
            if (living.FirstOrDefault(e => e.SlotName == slot) is { } jr)
            {
                return jr;
            }
        }
        return null;
    }

    private async Task Guard()
    {
        EnemyPresenter.Pose(Creature, "CellJr", "blast", "stand", 0.5f);
        var brothers = CombatState.Enemies.Where(static e => e.IsAlive && e.Monster is CellJr).ToList();
        foreach (var jr in brothers)
        {
            await CreatureCmd.GainBlock(jr, GohanBalance.CellJrMimicGuardBlock, ValueProp.Move, null);
        }
    }

    public override Task BeforeCombatStart()
    {
        EnemyPresenter.Enter(Creature, 1.6f);
        return PowerCmd.Apply<BrotherhoodPower>(new ThrowingPlayerChoiceContext(), Creature, 1, Creature, null);
    }

    public override Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (target == Creature && result.UnblockedDamage > 0)
        {
            EnemyPresenter.Hurt(Creature);
        }
        return Task.CompletedTask;
    }

    private async Task Attack(string pose, int damage, int hits)
    {
        EnemyPresenter.Pose(Creature, "CellJr", pose, "stand", pose == "kick" ? 0.75f : 0.6f);
        if (pose == "kick")
        {
            EnemyPresenter.CellJrKick(Creature);
        }
        else
        {
            EnemyPresenter.CellJrBlast(Creature);
        }
        await Cmd.Wait(pose == "kick" ? 0.14f : 0.26f);
        await DamageCmd.Attack(damage).WithHitCount(hits).FromMonster(this)
            .WithNoAttackerAnim().WithHitFx("vfx/vfx_attack_blunt").Execute(null);
    }
}

public sealed class CellJrMimicPower : CustomPowerModel
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;
    public override string CustomPackedIconPath => GohanAssets.PowerIconOrFallback("cell_jr_mimic", ModelDb.Power<DuplicationPower>().PackedIconPath);
    public override string CustomBigIconPath => GohanAssets.PowerBigIconOrFallback("cell_jr_mimic", ModelDb.Power<DuplicationPower>().ResolvedBigIconPath);

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("Hits", GohanBalance.CellJrMimicKickHits),
        new DynamicVar("Block", GohanBalance.CellJrMimicGuardBlock),
    ];
}
