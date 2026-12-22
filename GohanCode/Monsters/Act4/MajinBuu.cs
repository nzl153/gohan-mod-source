#nullable enable
using BaseLib.Abstracts;
using GohanMod.GohanCode.Cards.Ancient;
using GohanMod.GohanCode.Cards.Status;
using GohanMod.GohanCode.Cards.Token;
using GohanMod.GohanCode.Pets;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Ascension;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.ValueProps;

namespace GohanMod.GohanCode.Monsters.Act4;

public sealed class MajinBuu : CustomMonsterModel
{
    private const string VisualPath = "res://Gohan/Scenes/Monsters/majin_buu.tscn";
    private const string AbsorbMove = "ABSORB";

    private static int FatHp => AscensionHelper.GetValueIfAscension(
        AscensionLevel.ToughEnemies, GohanBalance.FatBuuHpAscension, GohanBalance.FatBuuHp);
    private static int SuperHp => AscensionHelper.GetValueIfAscension(
        AscensionLevel.ToughEnemies, GohanBalance.SuperBuuHpAscension, GohanBalance.SuperBuuHp);
    private static int BellyDamage => AscensionHelper.GetValueIfAscension(
        AscensionLevel.DeadlyEnemies, GohanBalance.FatBuuBellyAscension, GohanBalance.FatBuuBelly);
    private static int FlurryDamage => AscensionHelper.GetValueIfAscension(
        AscensionLevel.DeadlyEnemies, GohanBalance.FatBuuFlurryAscension, GohanBalance.FatBuuFlurry);
    private static int AngryDamage => AscensionHelper.GetValueIfAscension(
        AscensionLevel.DeadlyEnemies, GohanBalance.FatBuuAngryAscension, GohanBalance.FatBuuAngry);
    private static int AngryStrength => AscensionHelper.GetValueIfAscension(
        AscensionLevel.DeadlyEnemies, GohanBalance.FatBuuAngryStrengthAscension, GohanBalance.FatBuuAngryStrength);
    private static int BlastDamage => AscensionHelper.GetValueIfAscension(
        AscensionLevel.DeadlyEnemies, GohanBalance.SuperBuuBlastAscension, GohanBalance.SuperBuuBlast);
    private static int AbsorbDamage => AscensionHelper.GetValueIfAscension(
        AscensionLevel.DeadlyEnemies, GohanBalance.SuperBuuAbsorbAscension, GohanBalance.SuperBuuAbsorb);
    private static int KamehamehaDamage => AscensionHelper.GetValueIfAscension(
        AscensionLevel.DeadlyEnemies, GohanBalance.SuperBuuKamehamehaAscension, GohanBalance.SuperBuuKamehameha);
    internal static int AllyDeathStrength => AscensionHelper.GetValueIfAscension(
        AscensionLevel.DeadlyEnemies, GohanBalance.BuuAllyDeathStrengthAscension, GohanBalance.BuuAllyDeathStrength);

    private Dictionary<Player, Rng> _sweetsRng = null!;
    // 糖 → 原牌的复制品。引擎变牌后会把原牌移出战斗状态，所以变之前先照原版「梦魇」的做法复制一张存着。
    // 怪物模型按模板浅拷贝，开战时再建，避免上一场的糖串进来。
    private Dictionary<CardModel, CardModel> _sweetOriginals = null!;
    private MoveState _superFirstMove = null!;
    private bool _super;
    private bool _phaseTransitionPending;

    public override string CustomVisualPath => VisualPath;
    protected override string VisualsPath => VisualPath;
    public override int MinInitialHp => FatHp;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;
    public override LocString Title => _super ? L10NMonsterLookup(Id.Entry + ".superName") : base.Title;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var belly = new MoveState("BELLY", _ => AttackAndBlock("fat_belly", BellyDamage), new SingleAttackIntent(BellyDamage), new DefendIntent());
        var flurry = new MoveState("FLURRY", _ => Attack("fat_flurry", FlurryDamage, GohanBalance.FatBuuFlurryHits), new MultiAttackIntent(FlurryDamage, GohanBalance.FatBuuFlurryHits));
        var angry = new MoveState("ANGRY", Angry, new SingleAttackIntent(AngryDamage), new BuffIntent());
        belly.FollowUpState = flurry;
        flurry.FollowUpState = angry;
        angry.FollowUpState = belly;

        var blast = new MoveState("BLAST", Blast, new MultiAttackIntent(BlastDamage, GohanBalance.SuperBuuBlastHits)) { MustPerformOnceBeforeTransitioning = true };
        var absorb = new MoveState(AbsorbMove, _ => Attack("super_absorb", AbsorbDamage), new SingleAttackIntent(AbsorbDamage), new BuuAbsorbIntent());
        var kamehameha = new MoveState("KAMEHAMEHA", _ => AttackAndBlock("super_kamehameha", KamehamehaDamage), new SingleAttackIntent(KamehamehaDamage), new DefendIntent());
        blast.FollowUpState = absorb;
        absorb.FollowUpState = kamehameha;
        kamehameha.FollowUpState = blast;
        _superFirstMove = blast;
        return new MonsterMoveStateMachine([belly, flurry, angry, blast, absorb, kamehameha], belly);
    }

    public override async Task BeforeCombatStart()
    {
        _sweetsRng = new();
        _sweetOriginals = new();
        await Apply<RegenPower>(RegenFromMaxHp(GohanBalance.FatBuuRegenPercent));
        await Apply<BuuCandyPower>(1);
        EnemyPresenter.Enter(Creature, 1.4f);
    }

    public override Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (target == Creature && result.UnblockedDamage > 0)
        {
            EnemyPresenter.Hurt(Creature);
        }
        return Task.CompletedTask;
    }

    public override bool ShouldDie(Creature creature) => creature != Creature || _super;

    public override decimal ModifyHpLostAfterOsty(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource
#if STS2_V115
        , DamagePreviewTiming timing
#endif
        )
    {
        if (target != Creature || _super)
        {
            return amount;
        }
        return _phaseTransitionPending ? 0m : Math.Min(amount, Math.Max(0, Creature.CurrentHp - 1));
    }

    public override Task AfterCurrentHpChanged(Creature creature, decimal delta)
    {
        if (creature == Creature && !_super && delta < 0 && creature.CurrentHp <= 1)
        {
            _phaseTransitionPending = true;
        }
        return Task.CompletedTask;
    }

    public override async Task AfterPreventingDeath(Creature creature)
    {
        if (creature != Creature || _super)
        {
            return;
        }

        _phaseTransitionPending = true;
        await CreatureCmd.SetCurrentHp(Creature, 1);
    }

    public override Task AfterAttack(PlayerChoiceContext choiceContext, AttackCommand command) =>
        command.ModelSource is CardModel ? Task.CompletedTask : TransformIfPending(command.Attacker == Creature);

    public override Task AfterCardPlayedLate(PlayerChoiceContext choiceContext, CardPlay cardPlay) => TransformIfPending();

    public override Task AfterPotionUsed(PotionModel potion, Creature? target) => TransformIfPending();

    public override Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants) => TransformIfPending();

    private async Task TransformIfPending(bool ownAttackEnded = false)
    {
        if (!_phaseTransitionPending || (IsPerformingMove && !ownAttackEnded))
        {
            return;
        }

        _phaseTransitionPending = false;
        _super = true;
        var hp = Creature.ScaleHpForMultiplayer(SuperHp, CombatState.Encounter, CombatState.Players.Count, CombatState.RunState.CurrentActIndex);
        await CreatureCmd.SetMaxAndCurrentHp(Creature, hp);
        foreach (var power in Creature.Powers.Where(power => power.TypeForCurrentAmount == PowerType.Buff).ToArray())
        {
            await PowerCmd.Remove(power);
        }
        await CreatureCmd.LoseBlock(new ThrowingPlayerChoiceContext(), Creature, Creature.Block, null);
        await Apply<RegenPower>(RegenFromMaxHp(GohanBalance.SuperBuuRegenPercent));
        await Apply<BuuChocolatePower>(1);
        EnemyPresenter.BuuTransform(Creature);
        SetMoveImmediate(_superFirstMove, forceTransition: true);
    }

    public override Task BeforeSideTurnStart(PlayerChoiceContext choiceContext, CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (side == CombatSide.Player)
        {
            // 抽牌钩子可能等待联机选择，先按玩家顺序分配随机流。
            _sweetsRng.Clear();
            foreach (var player in combatState.Players.Where(p => p.Creature.IsAlive && participants.Contains(p.Creature)))
            {
                _sweetsRng.Add(player, new Rng((ulong)RunRng.CombatCardSelection.NextInt()));
            }
        }
        return Task.CompletedTask;
    }

    public override async Task AfterPlayerTurnStartLate(PlayerChoiceContext choiceContext, Player player)
    {
        // 魔贯光杀炮、种子这类回合开始的伤害不走出牌/攻击钩子，在这里补上变身
        await TransformIfPending();
        if (!_sweetsRng.Remove(player, out var rng) || !player.Creature.IsAlive || !Creature.IsAlive)
        {
            return;
        }

        // 路线首牌和神饭/野兽变身牌每场只发一次，被变糖就再也拿不回来。
        var cards = PileType.Hand.GetPile(player).Cards
            .Where(card => card is not (BuuSweet or GohanTransformSaiyaman or GohanHandsOffPan or GohanSummonGoten
                or GohanUltimateTransform or GohanBeastTransform))
            .ToArray();
        if (cards.Length == 0)
        {
            return;
        }

        var original = cards[rng.NextInt(cards.Length)];
        EnemyPresenter.BuuSweetBeam(Creature, original);
        await Cmd.Wait(0.15f);
        var keep = original.CreateClone();
        // 克隆会清掉牌组关联，补回去，魔闪光这类永久成长才写得回牌组。
        keep.DeckVersion = original.DeckVersion;
        var result = _super
            ? await CardCmd.TransformTo<BuuChocolate>(original)
            : await CardCmd.TransformTo<BuuCandy>(original);
        if (result is { cardAdded: { } sweet })
        {
            _sweetOriginals[sweet] = keep;
        }
    }

    public override async Task BeforeSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side != CombatSide.Player || !Creature.IsAlive)
        {
            return;
        }

        // 吸收先结算：留在手里的糖一起被吞，不再还原。
        if (NextMove.Id == AbsorbMove && Creature.HasPower<BuuAbsorbPower>())
        {
            await Absorb(choiceContext);
        }

        await RestoreUneatenSweets();
    }

    private async Task RestoreUneatenSweets()
    {
        var pending = _sweetOriginals.ToArray();
        _sweetOriginals.Clear();
        foreach (var (sweet, keep) in pending)
        {
            // 留在手里或被弃掉的都算没吃；打出、消耗、被吸收的不还。
            if (sweet.Pile?.Type is not (PileType.Hand or PileType.Discard) || !Creature.IsAlive)
            {
                continue;
            }

            await CardPileCmd.RemoveFromCombat(sweet);
            await CardPileCmd.Add(keep, PileType.Draw, CardPilePosition.Top);
        }
    }

    private async Task Absorb(PlayerChoiceContext choiceContext)
    {
        await PowerCmd.Remove<BuuAbsorbPower>(Creature);
        var hands = CombatState.Players.Where(player => player.Creature.IsAlive)
            .SelectMany(player => PileType.Hand.GetPile(player).Cards).ToArray();
        EnemyPresenter.BuuAbsorb(Creature, hands);
        await Cmd.Wait(0.45f);
        int exhausted = 0;
        foreach (var card in hands)
        {
            if (!Creature.IsAlive)
            {
                return;
            }
            if (card.Pile?.Type == PileType.Hand && await CardCmd.Exhaust(choiceContext, card) is { success: true })
            {
                exhausted++;
            }
        }

        var gotens = CombatState.Allies.Where(ally => ally.IsAlive && ally.Monster is GotenPet).ToArray();
        if (gotens.Length > 0 && Creature.IsAlive)
        {
            await CreatureCmd.Kill(gotens, force: true);
        }
        int strength = Math.Min(GohanBalance.SuperBuuAbsorbMaxStrength, exhausted) + (gotens.Length > 0 ? GohanBalance.SuperBuuAbsorbGotenStrength : 0);
        if (strength > 0 && Creature.IsAlive)
        {
            await Apply<StrengthPower>(strength);
        }
    }

    public override Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature,
#if STS2_V113
        CardModel? source,
#endif
        bool wasRemovalPrevented, float deathAnimLength) =>
        !wasRemovalPrevented && creature.IsPlayer && Creature.IsAlive && CombatState.Players.Count > 1
            ? Apply<StrengthPower>(AllyDeathStrength)
            : Task.CompletedTask;

    private int RegenFromMaxHp(int percent) => Math.Max(1, Creature.MaxHp * percent / 100);

    private Task Apply<T>(int amount) where T : PowerModel =>
        PowerCmd.Apply<T>(new ThrowingPlayerChoiceContext(), Creature, amount, Creature, null);

    private async Task Attack(string pose, int damage, int hits = 1)
    {
        EnemyPresenter.Pose(Creature, "Buu", pose, _super ? "super_stand" : "fat_stand", 0.9f);
        // 先放招式表现，等到命中那一刻再结算伤害。
        float windup = pose switch
        {
            "fat_belly" => 0.28f,
            "fat_flurry" => 0.12f,
            "super_blast" => 0.22f,
            "super_kamehameha" => 0.45f,
            _ => 0.15f,
        };
        switch (pose)
        {
            case "fat_belly": EnemyPresenter.BuuBelly(Creature); break;
            case "fat_flurry": EnemyPresenter.BuuFlurry(Creature); break;
            case "super_blast": EnemyPresenter.BuuBlast(Creature); break;
            case "super_kamehameha": EnemyPresenter.BuuKamehameha(Creature); break;
            default: EnemyPresenter.BuuStrike(Creature); break;
        }
        await Cmd.Wait(windup);
        await DamageCmd.Attack(damage).WithHitCount(hits).FromMonster(this)
            .WithNoAttackerAnim().WithHitFx("vfx/vfx_attack_blunt").Execute(null);
    }

    private async Task AttackAndBlock(string pose, int damage)
    {
        bool wasSuper = _super;
        await Attack(pose, damage);
        if (Creature.IsAlive && _super == wasSuper)
        {
            await CreatureCmd.GainBlock(Creature, GohanBalance.BuuAttackFollowUpBlock, ValueProp.Move, null);
        }
    }

    private async Task Angry(IReadOnlyList<Creature> _)
    {
        bool wasSuper = _super;
        EnemyPresenter.Pose(Creature, "Buu", "fat_angry", "fat_stand", 1f);
        EnemyPresenter.BuuAngry(Creature);
        await Cmd.Wait(0.28f);
        // 先打再加力量，避免实际伤害高于意图显示的数值。
        await DamageCmd.Attack(AngryDamage).FromMonster(this)
            .WithNoAttackerAnim().WithHitFx("vfx/vfx_attack_blunt").Execute(null);
        if (Creature.IsAlive && _super == wasSuper)
        {
            await Apply<StrengthPower>(AngryStrength);
        }
    }

    private async Task Blast(IReadOnlyList<Creature> _)
    {
        await Attack("super_blast", BlastDamage, GohanBalance.SuperBuuBlastHits);
        if (Creature.IsAlive)
        {
            await Apply<BuuAbsorbPower>(1);
        }
    }
}

internal sealed class BuuAbsorbIntent : DebuffIntent
{
    protected override LocString GetIntentDescription(IEnumerable<Creature> targets, Creature owner) =>
        new("powers", "GOHANMOD-BUU_ABSORB_POWER.description");
}
