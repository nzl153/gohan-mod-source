using BaseLib.Abstracts;
using GohanMod.GohanCode.Cards;
using GohanMod.GohanCode.Growth;
using GohanMod.GohanCode.Relics;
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
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;

namespace GohanMod.GohanCode.Monsters;

/// <summary>
/// 栽培人：三只一组的第一幕精英。按站位错开节奏，轮到的那只抱住玩家、下回合自爆；抱住期间被打死就不炸。
/// first：利爪 → 抱住 → 自爆；second：酸液 → 利爪 → 抱住 → 自爆；third：利爪 → 酸液 → 利爪 → 抱住 → 自爆。
/// </summary>
public sealed class Saibaman : CustomMonsterModel
{
    private const string VisualPath = "res://Gohan/Scenes/Monsters/saibaman.tscn";

    public override string CustomVisualPath => VisualPath;
    protected override string VisualsPath => VisualPath;
    public override bool HasDeathSfx => false;

    public override int MinInitialHp => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, GohanBalance.SaibamanHpAscension, GohanBalance.SaibamanHp);
    public override int MaxInitialHp => MinInitialHp;

    private static int ClawDamage => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, GohanBalance.SaibamanClawAscension, GohanBalance.SaibamanClaw);
    private static int AcidDamage => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, GohanBalance.SaibamanAcidAscension, GohanBalance.SaibamanAcid);
    private static int ExplodeDamage => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, GohanBalance.SaibamanExplodeAscension, GohanBalance.SaibamanExplode);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var explode = new MoveState("EXPLODE", Explode, new DeathBlowIntent(() => ExplodeDamage));
        var grab = new MoveState("GRAB", Grab, new BuffIntent()) { FollowUpState = explode };
        var claw3 = new MoveState("CLAW_LAST", Claw, new SingleAttackIntent(ClawDamage)) { FollowUpState = grab };
        var acid2 = new MoveState("ACID_LATE", Acid, new SingleAttackIntent(AcidDamage), new DebuffIntent()) { FollowUpState = claw3 };
        var claw2 = new MoveState("CLAW_MID", Claw, new SingleAttackIntent(ClawDamage)) { FollowUpState = grab };
        var acid1 = new MoveState("ACID", Acid, new SingleAttackIntent(AcidDamage), new DebuffIntent()) { FollowUpState = claw2 };
        var claw1 = new MoveState("CLAW", Claw, new SingleAttackIntent(ClawDamage)) { FollowUpState = grab };
        var claw0 = new MoveState("CLAW_OPEN", Claw, new SingleAttackIntent(ClawDamage)) { FollowUpState = acid2 };
        // 自爆后就死了，不会再轮回来；保险起见接回利爪。
        explode.FollowUpState = claw1;

        var init = new ConditionalBranchState("INIT_MOVE");
        init.AddState(claw1, () => Creature.SlotName == "first");
        init.AddState(acid1, () => Creature.SlotName == "second");
        init.AddState(claw0, () => Creature.SlotName != "first" && Creature.SlotName != "second");
        return new MonsterMoveStateMachine([claw0, claw1, acid1, claw2, acid2, claw3, grab, explode], init);
    }

    public override Task BeforeCombatStart()
    {
        // 第一只负责给每个还没有种子的玩家挂上额外奖励（打赢才会领到）。
        if (Creature.SlotName == "first" && CombatState?.RunState?.CurrentRoom is CombatRoom room)
        {
            foreach (var player in CombatState.Players.Where(static p => p.GetRelic<SaibamanSeed>() == null))
            {
                // 读档重进战斗时房间里已经挂过了。
                if (room.ExtraRewards.TryGetValue(player, out var existing) && existing.OfType<RelicReward>().Any())
                {
                    continue;
                }

                room.AddExtraReward(player, new RelicReward(ModelDb.Relic<SaibamanSeed>().ToMutable(), player));
            }
        }

        SaibamanVisuals.Emerge(Creature);
        return Task.CompletedTask;
    }

    public override Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result, ValueProp props, Creature dealer, CardModel cardSource)
    {
        if (target == Creature && result.UnblockedDamage > 0)
        {
            SaibamanVisuals.Hurt(Creature);
        }

        return Task.CompletedTask;
    }

    private Task Attack(int damage, string hitFx) =>
        DamageCmd.Attack(damage).FromMonster(this).WithNoAttackerAnim().WithHitFx(hitFx).Execute(null);

    private async Task Claw(IReadOnlyList<Creature> targets)
    {
        SaibamanVisuals.Lunge(Creature);
        await Attack(ClawDamage, "vfx/vfx_attack_slash");
    }

    private async Task Acid(IReadOnlyList<Creature> targets)
    {
        SaibamanVisuals.Spit(Creature, targets);
        await Attack(AcidDamage, "vfx/vfx_attack_blunt");
        await PowerCmd.Apply<WeakPower>(new ThrowingPlayerChoiceContext(), targets.Where(static t => t.IsAlive).ToList(), GohanBalance.SaibamanAcidWeak, Creature, null);
    }

    private async Task Grab(IReadOnlyList<Creature> targets)
    {
        SaibamanVisuals.Grab(Creature);
        await PowerCmd.Apply<SaibamanGrabPower>(new ThrowingPlayerChoiceContext(), Creature, 1m, Creature, null);
        // 原作里悟饭被栽培人吓坏了。
        foreach (var target in targets.Where(static t => t.IsAlive && GohanGrowth.IsGohan(t.Player)))
        {
            await GohanFearHelper.AddFearAsync(target.Player, PileType.Hand, GohanBalance.SaibamanGrabFear);
        }

        // 卡卡罗特正相反：根本不当回事。
        var kakarots = targets.Where(static t => t.IsAlive && SaibamenElitePoolPatch.IsKakarot(t.Player)).ToList();
        if (kakarots.Count > 0)
        {
            await PowerCmd.Apply<StrengthPower>(new ThrowingPlayerChoiceContext(), kakarots, GohanBalance.SaibamanGrabKakarotStrength, Creature, null);
            kakarots.ForEach(SaibamanVisuals.Shrug);
        }
    }

    private async Task Explode(IReadOnlyList<Creature> targets)
    {
        SaibamanVisuals.Explode(Creature);
        // 引擎给的目标含早已倒下的队友，只给这一下炸到的人放坑
        var alive = targets.Where(t => t.IsAlive).ToList();
        await Attack(ExplodeDamage, "vfx/vfx_attack_blunt");
        foreach (var target in alive)
        {
            SaibamanVisuals.Crater(target);
        }

        if (Creature.IsAlive)
        {
            await CreatureCmd.Kill(Creature, force: true);
        }
    }
}
