using BaseLib.Abstracts;
using GohanMod.GohanCode.Cards;
using GohanMod.GohanCode.Cards.Ancient;
using GohanMod.GohanCode.Cards.Status;
using GohanMod.GohanCode.Cards.Token;
using GohanMod.GohanCode.Forms;
using GohanMod.GohanCode.Future;
using GohanMod.GohanCode.Growth;
using GohanMod.GohanCode.Powers;
using GohanMod.GohanCode.Presentation;
using GohanMod.GohanCode.Trial;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.ValueProps;

namespace GohanMod.GohanCode.Potential;

/// <summary>
/// GohanRunHooks.BeforeCombatStart 为每位悟饭挂载追踪器。受击、出牌和层数变化由引擎钩子派发。
/// 这里结算首次掉血、觉醒形态、爆发与衍生牌。门槛和形态加成在 GohanBalance 的能力段。
/// </summary>
public sealed class PotentialTrackerPower : CustomPowerModel
{
    // bit0 常驻哨兵，保证 Amount 始终 ≥ 1，不会被引擎因归零自动移除。
    private const int BitSentinel = 1 << 0;
    private const int BitHpLossTriggeredThisRound = 1 << 1;
    private const int BitBurstTriggeredThisCombat = 1 << 2;
    private const int BitHeadbuttPending = 1 << 3;
    private const int BitWasAwakened = 1 << 4;
    private const int BitOpeningCardGranted = 1 << 5;
    private const int BitTorturePending = 1 << 6;
    private const int BitUltimateCardPending = 1 << 7;
    private const int BitBeastCardGrantedThisCombat = 1 << 8;
    private const int BitBeastCardPending = 1 << 9;
    private const int BitGotenDiedThisCombat = 1 << 10;
    private const int BitIsThatAllPending = 1 << 11;
    private const int BitUltimateMasenkoPending = 1 << 12;
    private const int BitCannotFallYetUsed = 1 << 13;
    private const int BitTimidPlayedThisRound = 1 << 14;
    private const int BitPerfectScoreTriggeredThisCombat = 1 << 15;
    // 16~23 位：「被逼急了」记录自上个己方回合结束以来的掉血次数。
    private const int HpLossCountShift = 16;
    private const int HpLossCountMask = 0xFF << HpLossCountShift;
    private const int BitInsightPending = 1 << 24;

    private int _appliedAwakenedStrength;
    private int _appliedAwakenedDexterity;

    public override PowerInstanceType InstanceType => PowerInstanceType.None;
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    protected override bool IsVisibleInternal => false;

    private sealed class GriefData
    {
        public readonly HashSet<ulong> DamagedTeammatesThisRound = new();
    }

    protected override object InitInternalData() => new GriefData();

    private bool HasTriggeredHpLossThisRound => (Amount & BitHpLossTriggeredThisRound) != 0;
    private bool HasTriggeredBurstThisCombat => (Amount & BitBurstTriggeredThisCombat) != 0;
    private bool HasGrantedBeastCard => (Amount & BitBeastCardGrantedThisCombat) != 0;

    public static bool HasLostHpThisRound(Creature creature) =>
        creature?.GetPower<PotentialTrackerPower>()?.HasTriggeredHpLossThisRound == true;

    public static int HpLossCountSinceLastTurnEnd(Creature creature) =>
        creature?.GetPower<PotentialTrackerPower>() is { } tracker ? (tracker.Amount & HpLossCountMask) >> HpLossCountShift : 0;

    /// <summary>「悟空的信任」在场时使用较低的爆发门槛。</summary>
    public static int BurstThresholdFor(Creature creature) =>
        creature?.HasPower<GokusTrustPower>() == true ? GohanBalance.GokusTrustBurstThreshold : GohanBalance.BurstThreshold;

    public static bool HasGrantedBeastCardThisCombat(Creature creature) =>
        creature?.GetPower<PotentialTrackerPower>()?.HasGrantedBeastCard == true;

    public static bool HasGotenDiedThisCombat(Creature creature) =>
        creature?.GetPower<PotentialTrackerPower>() is { } tracker
        && (tracker.Amount & BitGotenDiedThisCombat) != 0;

    internal static void MarkGotenDied(Creature creature)
    {
        if (creature?.GetPower<PotentialTrackerPower>() is { } tracker)
        {
            tracker.SetAmount(tracker.Amount | BitGotenDiedThisCombat, silent: true);
        }
    }

    public static bool HasUsedCannotFallYet(Creature creature) =>
        creature?.GetPower<PotentialTrackerPower>() is { } tracker
        && (tracker.Amount & BitCannotFallYetUsed) != 0;

    internal static void MarkCannotFallYetUsed(Creature creature)
    {
        if (creature?.GetPower<PotentialTrackerPower>() is { } tracker)
        {
            tracker.SetAmount(tracker.Amount | BitCannotFallYetUsed, silent: true);
        }
    }

    public static bool HasPlayedTimidThisRound(Creature creature) =>
        creature?.GetPower<PotentialTrackerPower>() is { } tracker
        && (tracker.Amount & BitTimidPlayedThisRound) != 0;

    public static bool HasTriggeredPerfectScoreThisCombat(Creature creature) =>
        creature?.GetPower<PotentialTrackerPower>() is { } tracker
        && (tracker.Amount & BitPerfectScoreTriggeredThisCombat) != 0;

    internal static void MarkPerfectScoreTriggered(Creature creature)
    {
        if (creature?.GetPower<PotentialTrackerPower>() is { } tracker)
        {
            tracker.SetAmount(tracker.Amount | BitPerfectScoreTriggeredThisCombat, silent: true);
        }
    }

    public static async Task EnsureAttachedAsync(PlayerChoiceContext choiceContext, Creature creature)
    {
        if (creature.GetPower<PotentialTrackerPower>() != null)
        {
            return;
        }

        await PowerCmd.Apply<PotentialTrackerPower>(choiceContext, creature, BitSentinel, creature, null, silent: true);
    }

    /// <summary>
    /// 优先将衍生牌加入手牌；若当前满手则挂待发位，在出牌腾出空位或下回合开始时补发，避免被挤进弃牌堆。
    /// </summary>
    internal static async Task DeliverOrQueueCardAsync<TCard>(Player player)
        where TCard : CardModel
    {
        var creature = player?.Creature;
        if (creature == null || !creature.IsAlive || !CombatManager.Instance.IsInProgress)
        {
            return;
        }

        if (creature.GetPower<PotentialTrackerPower>() is { } tracker)
        {
            var pendingBit = ResolvePendingBit<TCard>();
            if (pendingBit != 0)
            {
                tracker.SetAmount(tracker.Amount | pendingBit, silent: true);
                await tracker.TryDeliverPendingCardsAsync();
                return;
            }
        }

        var combatState = creature.CombatState;
        if (combatState != null)
        {
            var card = combatState.CreateCard<TCard>(player);
            await CardPileCmd.AddGeneratedCardToCombat(card, PileType.Hand, player);
        }
    }

    public override decimal ModifyMaxEnergy(Player player, decimal amount)
    {
        if (player != Owner.Player)
        {
            return amount;
        }

        return amount + GohanGrowth.GetStudyMaxEnergyBonus(player);
    }

    public override async Task BeforeCombatStartLate()
    {
        var player = Owner.Player;
        if (player == null || !Owner.IsAlive)
        {
            return;
        }

        var ctx = new ThrowingPlayerChoiceContext();
        var elderKai = GohanGrowth.GetElderKaiPotential(player);
        if (elderKai > 0)
        {
            await PotentialPower.AddAsync(ctx, Owner, elderKai, null);
        }

        var trainStrength = GohanGrowth.ConsumePendingTrainStrength(player);
        if (trainStrength > 0)
        {
            await PowerCmd.Apply<StrengthPower>(ctx, Owner, trainStrength, Owner, null);
        }

        await ApplyGrowthBonusAsync(ctx, GohanGrowth.ConsumePendingBonus(player));

        if (!Owner.IsAlive || GohanGrowth.GetRoute(player) != GohanRoute.Fighter)
        {
            return;
        }

        await PowerCmd.Apply<StrengthPower>(ctx, Owner, GohanBalance.FighterStartStrength, Owner, null);
        if (!Owner.IsAlive)
        {
            return;
        }

        await PowerCmd.Apply<DexterityPower>(ctx, Owner, GohanBalance.FighterStartDexterity, Owner, null);

        var combatCards = player.PlayerCombatState?.AllCards;
        if (combatCards == null)
        {
            return;
        }

        foreach (var card in combatCards.ToList())
        {
            if (GohanCardRules.ShouldUpgradeInCombatAsAwakened(card) && card.IsUpgradable)
            {
                CardCmd.Upgrade(card, CardPreviewStyle.None);
            }
        }
    }

    // 战后学习 / 锻炼选中的临时收益：开战时从存档取出就清掉，之后只活在这场战斗里，下一场不会再发。
    private async Task ApplyGrowthBonusAsync(PlayerChoiceContext ctx, GohanGrowthBonus bonus)
    {
        if (!Owner.IsAlive)
        {
            return;
        }

        switch (bonus)
        {
            case GohanGrowthBonus.Prep:
                // 原版学习的首回合能量：第一回合重置能量后结算。
                await PowerCmd.Apply<EnergyNextTurnPower>(ctx, Owner, GohanBalance.GrowthBonusPrepEnergy, Owner, null);
                break;
            case GohanGrowthBonus.Reading:
                // 开战前挂上，第一回合开始时快照到层数，抽牌阶段多抽，抽完自行移除。
                await PowerCmd.Apply<DrawCardsNextTurnPower>(ctx, Owner, GohanBalance.GrowthBonusReadingDraw, Owner, null);
                break;
            case GohanGrowthBonus.Insight:
                SetAmount(Amount | BitInsightPending, silent: true);
                break;
            case GohanGrowthBonus.Solve:
                await PowerCmd.Apply<ProblemSolvingPower>(ctx, Owner, 1, Owner, null);
                break;
            case GohanGrowthBonus.Strength:
                await PowerCmd.Apply<StrengthPower>(ctx, Owner, GohanBalance.GrowthBonusStrength, Owner, null);
                break;
            case GohanGrowthBonus.Reflex:
                await PowerCmd.Apply<DexterityPower>(ctx, Owner, GohanBalance.GrowthBonusDexterity, Owner, null);
                break;
            case GohanGrowthBonus.Sparring:
                // 同原版船锚：开战获得的格挡第一回合不清除，Unpowered 不吃敏捷。
                await CreatureCmd.GainBlock(Owner, GohanBalance.GrowthBonusBlock, ValueProp.Unpowered, null);
                break;
            case GohanGrowthBonus.Potential:
                await PotentialPower.AddAsync(ctx, Owner, GohanBalance.GrowthBonusPotential, null);
                break;
        }
    }

    public override Task AfterCardEnteredCombat(CardModel card)
    {
        var player = Owner.Player;
        if (player != null
            && card.Owner == player
            && GohanGrowth.GetRoute(player) == GohanRoute.Fighter
            && !GohanFuture.IsActive(Owner)
            && GohanCardRules.ShouldUpgradeInCombatAsAwakened(card)
            && card.IsUpgradable)
        {
            CardCmd.Upgrade(card, CardPreviewStyle.None);
        }

        return Task.CompletedTask;
    }

    public override async Task AfterEnergyReset(Player player)
    {
        if (player != Owner.Player || CombatState?.RoundNumber != 1)
        {
            return;
        }

        var studyEnergy = GohanGrowth.ConsumePendingStudyEnergy(player);
        if (studyEnergy > 0)
        {
            await PlayerCmd.GainEnergy(studyEnergy, player);
        }
    }

    // 在抽牌和其他回合开始自伤之前重置，新回合的第一次掉血与队友悲愤计数才不会被上一回合的标志吞掉。
    public override Task BeforeSideTurnStart(
        PlayerChoiceContext choiceContext,
        CombatSide side,
        IReadOnlyList<Creature> participants,
        ICombatState combatState)
    {
        if (side == CombatSide.Player && participants.Contains(Owner))
        {
            const int roundResetMask = BitHpLossTriggeredThisRound | BitTimidPlayedThisRound;
            if ((Amount & roundResetMask) != 0)
            {
                SetAmount(Amount & ~roundResetMask, silent: true);
            }

            GetInternalData<GriefData>().DamagedTeammatesThisRound.Clear();
        }

        return Task.CompletedTask;
    }

    public override Task AfterSideTurnEndLate(
        PlayerChoiceContext choiceContext,
        CombatSide side,
        IEnumerable<Creature> participants)
    {
        if (side == CombatSide.Player && participants.Contains(Owner) && (Amount & HpLossCountMask) != 0)
        {
            SetAmount(Amount & ~HpLossCountMask, silent: true);
        }

        return Task.CompletedTask;
    }

    // 成年三条路线的首回合开局牌在抽牌前发进手牌，确保不会因初始多抽被挤进弃牌堆。
    public override async Task BeforeHandDraw(
        Player player,
        PlayerChoiceContext choiceContext,
        ICombatState combatState)
    {
        if (player != Owner.Player
            || !Owner.IsAlive
            || !CombatManager.Instance.IsInProgress
            || CombatState?.RoundNumber != 1
            || (Amount & BitOpeningCardGranted) != 0
            || GohanGrowth.GetAge(player) != GohanAge.Adult)
        {
            return;
        }

        SetAmount(Amount | BitOpeningCardGranted, silent: true);
        CardModel openingCard = GohanGrowth.GetRoute(player) switch
        {
            GohanRoute.Balanced => combatState.CreateCard<GohanTransformSaiyaman>(player),
            GohanRoute.Fighter => combatState.CreateCard<GohanHandsOffPan>(player),
            GohanRoute.Scholar => combatState.CreateCard<GohanSummonGoten>(player),
            _ => null,
        };

        if (openingCard != null)
        {
            await CardPileCmd.AddGeneratedCardToCombat(openingCard, PileType.Hand, player);
        }
    }

    public override Task BeforeCardPlayed(CardPlay cardPlay)
    {
        if (cardPlay.Card.Owner == Owner.Player
            && GohanCardRules.IsTimidCardOrFace(cardPlay.Card, includeDoubleLife: true))
        {
            SetAmount(Amount | BitTimidPlayedThisRound, silent: true);
        }

        GohanCombatPresentation.OnCardPlayed(Owner.Player, cardPlay);
        return Task.CompletedTask;
    }

    public override Task AfterBlockGained(Creature creature, decimal amount, ValueProp props, CardModel cardSource)
    {
        if (creature == Owner && amount > 0)
        {
            GohanCombatPresentation.OnBlockGained(creature, cardSource);
        }

        return Task.CompletedTask;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Card.Owner == Owner.Player)
        {
            await TryDeliverPendingCardsAsync();
        }
    }

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player != Owner.Player)
        {
            return;
        }

        // 融会贯通：第一回合抽完牌后挂原版「下回合能量 / 抽牌」，第二回合结算；战斗提前结束就随战斗消失。
        if ((Amount & BitInsightPending) != 0)
        {
            SetAmount(Amount & ~BitInsightPending, silent: true);
            await PowerCmd.Apply<EnergyNextTurnPower>(choiceContext, Owner, GohanBalance.GrowthBonusInsightEnergy, Owner, null);
            await PowerCmd.Apply<DrawCardsNextTurnPower>(choiceContext, Owner, GohanBalance.GrowthBonusInsightDraw, Owner, null);
        }

        await TryDeliverPendingCardsAsync();

        if (!Owner.IsAlive || !CombatManager.Instance.IsInProgress)
        {
            return;
        }

        if (GohanFuture.IsActive(Owner))
        {
            return;
        }

        switch (GohanGrowth.GetRoute(player))
        {
            case GohanRoute.Scholar:
                var hadWeak = Owner.GetPower<WeakPower>() != null;
                var weak = await PowerCmd.Apply<WeakPower>(
                    choiceContext,
                    Owner,
                    GohanBalance.ScholarWeakPerTurn,
                    Owner,
                    null);
                // 玩家回合开始给自己挂新虚弱时，PowerCmd.Apply 会把 SkipNextDurationTick 设为 true（原为敌方上减益设计），
                // 关闭跳过可使 1 层虚弱在本轮结束后正常衰减，避免每回合叠加。
                if (!hadWeak && weak != null)
                {
                    weak.SkipNextDurationTick = false;
                }
                break;

            case GohanRoute.Fighter:
                if (!Owner.HasPower<TrainingJourneyPower>())
                {
                    await PotentialPower.AddAsync(choiceContext, Owner, GohanBalance.FighterPotentialPerTurn, null);
                }
                break;
        }
    }

    public override bool TryModifyEnergyCostInCombat(CardModel card, decimal originalCost, out decimal modifiedCost)
    {
        modifiedCost = originalCost;
        if (card.Owner?.Creature != Owner || originalCost <= 0m)
        {
            return false;
        }

        var delta = GohanCardRules.GetCombatEnergyCostDelta(card);
        if (delta == 0)
        {
            return false;
        }

        modifiedCost = Math.Max(0m, originalCost + delta);
        return true;
    }

    public override bool ShouldPlay(CardModel card, AutoPlayType autoPlayType)
    {
        if (card.Owner?.Creature == Owner && card is GohanCard gohanCard)
        {
            return GohanCardRules.CanPlayByRouteRules(gohanCard, Owner.Player);
        }

        return true;
    }

    // 致命一击引擎不发 AfterDamageReceived；被蜥蜴尾巴等救回、血量回升时，把这一击补结算给悟饭自己的掉血机制。
    private (DamageResult Result, ValueProp Props, Creature Dealer, CardModel Source)? _lethalHit;

    public override Task AfterDamageGiven(
        PlayerChoiceContext choiceContext,
        Creature dealer,
        DamageResult result,
        ValueProp props,
        Creature target,
        CardModel cardSource)
    {
        if (target == Owner && result.WasTargetKilled && Owner.IsDead && result.UnblockedDamage > 0)
        {
            _lethalHit = (result, props, dealer, cardSource);
        }

        return Task.CompletedTask;
    }

    public override async Task AfterCurrentHpChanged(Creature creature, decimal delta)
    {
        if (creature == Owner && delta < 0)
        {
            GohanCombatPresentation.OnHpLost(creature);
        }

        if (creature != Owner || delta <= 0 || _lethalHit is not { } hit || !Owner.IsAlive)
        {
            return;
        }

        _lethalHit = null;
        var context = new ThrowingPlayerChoiceContext();
        await AfterDamageReceived(context, Owner, hit.Result, hit.Props, hit.Dealer, hit.Source);
        foreach (var power in Owner.Powers.Where(static p => p is EnragedPotentialPower or WildernessSurvivalPower or SpecialBeamCannonPower or SaiyamanSuitPower).ToList())
        {
            await power.AfterDamageReceived(context, Owner, hit.Result, hit.Props, hit.Dealer, hit.Source);
        }

        if (Owner.Player?.GetRelic<GohanWeightedCape>() is { } cape)
        {
            await cape.AfterDamageReceived(context, Owner, hit.Result, hit.Props, hit.Dealer, hit.Source);
        }
    }

    public override async Task AfterDamageReceived(
        PlayerChoiceContext choiceContext,
        Creature target,
        DamageResult result,
        ValueProp props,
        Creature dealer,
        CardModel cardSource)
    {
        if (result.UnblockedDamage <= 0 || !Owner.IsAlive || !CombatManager.Instance.IsInProgress)
        {
            return;
        }

        if (target == Owner)
        {
            var lossCount = (Amount & HpLossCountMask) >> HpLossCountShift;
            if (lossCount < 0xFF)
            {
                SetAmount((Amount & ~HpLossCountMask) | ((lossCount + 1) << HpLossCountShift), silent: true);
            }

            if (!HasTriggeredHpLossThisRound)
            {
                // 先置位再 await，防止同段链式回调重入重复加层。
                SetAmount(Amount | BitHpLossTriggeredThisRound, silent: true);
                // 未来悟饭跳过默认首次掉血 +1 潜力（由决意每次掉血 +1 取代）。
                if (!GohanFuture.IsActive(Owner))
                {
                    await PotentialPower.AddAsync(choiceContext, Owner, GohanBalance.PotentialOnFirstHpLossPerTurn, null);
                }

                foreach (var power in Owner.Powers.ToList())
                {
                    if (power is IFirstHpLossListener listener && Owner.IsAlive && CombatManager.Instance.IsInProgress)
                    {
                        await listener.OnFirstHpLossThisRoundAsync(choiceContext, result);
                    }
                }
            }

            // 沙鲁期悲愤：自己受到伤害每段 +1（不限每回合一次）；未来悟饭停止计数。
            if (Owner.IsAlive
                && CombatManager.Instance.IsInProgress
                && !GohanFuture.IsActive(Owner)
                && GohanGrowth.GetAge(Owner.Player) == GohanAge.Cell)
            {
                await GriefPower.AddAsync(choiceContext, Owner, GohanBalance.GriefSelfHitGain);
            }

            return;
        }

        // 沙鲁期悲愤：联机每个队友每回合第一次受伤 +1；未来悟饭停止计数。
        if (target.IsPlayer
            && target.Side == Owner.Side
            && target.Player != null
            && !GohanFuture.IsActive(Owner)
            && GohanGrowth.GetAge(Owner.Player) == GohanAge.Cell
            && GetInternalData<GriefData>().DamagedTeammatesThisRound.Add(target.Player.NetId))
        {
            await GriefPower.AddAsync(choiceContext, Owner, GohanBalance.GriefAllyFirstHitGain);
        }
    }

#if STS2_V113
    public override async Task AfterDeath(
        PlayerChoiceContext choiceContext,
        Creature creature,
        CardModel source,
        bool wasRemovalPrevented,
        float deathAnimLength)
#else
    public override async Task AfterDeath(
        PlayerChoiceContext choiceContext,
        Creature creature,
        bool wasRemovalPrevented,
        float deathAnimLength)
#endif
    {
        if (wasRemovalPrevented
            || creature == Owner
            || !creature.IsPlayer
            || creature.Side != Owner.Side
            || !Owner.IsAlive
            || !CombatManager.Instance.IsInProgress
            || GohanFuture.IsActive(Owner)
            || GohanGrowth.GetAge(Owner.Player) != GohanAge.Cell)
        {
            return;
        }

        await GriefPower.AddAsync(choiceContext, Owner, GohanBalance.GriefAllyDeathGain);
    }

    public override async Task AfterPowerAmountChanged(
        PlayerChoiceContext choiceContext,
        PowerModel power,
        decimal amount,
        Creature applier,
        CardModel cardSource)
    {
        if (applier == Owner && power.Owner != Owner && amount > 0 && power.Type == PowerType.Debuff)
        {
            GohanCombatPresentation.OnDebuffApplied(Owner, power.Owner);
        }

        if (power.Owner != Owner || GohanFuture.IsActive(Owner))
        {
            return;
        }

        if (power is GohanRagePower ragePower)
        {
            await CheckBeastThresholdAsync(ragePower, amount);
            return;
        }

        if (power is GokusTrustPower && power.Owner == Owner)
        {
            await TryTriggerBurstAsync(choiceContext);
            return;
        }

        if (power is not PotentialPower)
        {
            return;
        }

        await SyncStanceAsync(choiceContext);

        // 成年后每获得或花费 1 层潜力，狂暴 +1；变神饭扣的那 10 层不算，免得一变神饭就满狂暴。
        var potentialDelta = Math.Abs((int)amount);
        if (potentialDelta > 0
            && cardSource is not GohanUltimateTransform
            && Owner.IsAlive
            && CombatManager.Instance.IsInProgress
            && GohanGrowth.GetAge(Owner.Player) == GohanAge.Adult
            && !HasGrantedBeastCard
            && !GohanFormState.IsBeast(Owner))
        {
            await GohanRagePower.AddAsync(choiceContext, Owner, potentialDelta);
        }

        if (amount > 0)
        {
            await TryTriggerBurstAsync(choiceContext);
        }
    }

    // 每场首次达到爆发门槛：潜力增加时检查；「悟空的信任」降门槛时也立刻检查一次。
    private async Task TryTriggerBurstAsync(PlayerChoiceContext choiceContext)
    {
        if (PotentialPower.Get(Owner) < BurstThresholdFor(Owner)
            || HasTriggeredBurstThisCombat
            || !Owner.IsAlive
            || !CombatManager.Instance.IsInProgress)
        {
            return;
        }

        switch (GohanGrowth.GetAge(Owner.Player))
        {
            case GohanAge.Namek:
                SetAmount(Amount | BitBurstTriggeredThisCombat, silent: true);
                await TriggerNamekBurstAsync(choiceContext);
                break;

            case GohanAge.Cell:
                SetAmount(Amount | BitBurstTriggeredThisCombat, silent: true);
                await TriggerCellBurstAsync(choiceContext);
                break;

            case GohanAge.Adult:
                if (GohanGrowth.GetRoute(Owner.Player) is GohanRoute.Balanced or GohanRoute.Fighter
                    && !GohanFormState.IsUltimate(Owner)
                    && !GohanFormState.IsBeast(Owner))
                {
                    SetAmount(Amount | BitBurstTriggeredThisCombat, silent: true);
                    SetAmount(Amount | BitUltimateCardPending, silent: true);
                    await TryDeliverPendingCardsAsync();
                }
                break;
        }
    }

    /// <summary>
    /// 检测当前潜力是否跨越觉醒门槛；若是，先更新状态位、同步觉醒超赛力敏，再通知所有 <see cref="IStanceChangeListener"/>。
    /// </summary>
    internal async Task SyncStanceAsync(PlayerChoiceContext choiceContext)
    {
        if (GohanFuture.IsActive(Owner))
        {
            if ((Amount & BitWasAwakened) != 0)
            {
                SetAmount(Amount & ~BitWasAwakened, silent: true);
            }

            // 从神饭等形态切过来时，移除旧形态会先回补常规觉醒力敏，这里收回。
            await SyncAwakeningBonusAsync(choiceContext);
            return;
        }

        var wasAwakened = (Amount & BitWasAwakened) != 0;
        var isAwakened = PotentialPower.IsAwakened(Owner);
        if (wasAwakened == isAwakened)
        {
            return;
        }

        // 先写状态位再派发，防止监听器内再次改动潜力时重复或遗漏触发。
        SetAmount(isAwakened ? (Amount | BitWasAwakened) : (Amount & ~BitWasAwakened), silent: true);
        if (!Owner.IsAlive || !CombatManager.Instance.IsInProgress)
        {
            return;
        }

        await SyncAwakeningBonusAsync(choiceContext);
        if (!Owner.IsAlive || !CombatManager.Instance.IsInProgress)
        {
            return;
        }

        var oldStance = wasAwakened ? GohanStance.Awakened : GohanStance.Timid;
        var newStance = isAwakened ? GohanStance.Awakened : GohanStance.Timid;
        var listeners = Owner.Powers.OfType<IStanceChangeListener>()
            .Concat(Owner.Player?.Relics.OfType<IStanceChangeListener>() ?? [])
            .ToList();
        foreach (var listener in listeners)
        {
            if (Owner.IsAlive && CombatManager.Instance.IsInProgress)
            {
                await listener.OnStanceChangedAsync(choiceContext, oldStance, newStance);
            }
        }
    }

    internal async Task SyncAwakeningBonusAsync(PlayerChoiceContext choiceContext)
    {
        if (!Owner.IsAlive || !CombatManager.Instance.IsInProgress)
        {
            return;
        }

        var (desiredStr, desiredDex) = ResolveDesiredAwakeningBonus();
        if (desiredStr > _appliedAwakenedStrength)
        {
            var delta = desiredStr - _appliedAwakenedStrength;
            _appliedAwakenedStrength += await GohanFormStats.ApplyOwnedBonusAsync<StrengthPower>(
                choiceContext,
                Owner,
                delta,
                null);
        }
        else if (desiredStr < _appliedAwakenedStrength)
        {
            var delta = _appliedAwakenedStrength - desiredStr;
            _appliedAwakenedStrength -= delta;
            await GohanFormStats.RollbackOwnedBonusAsync<StrengthPower>(Owner, delta);
        }

        if (!Owner.IsAlive || !CombatManager.Instance.IsInProgress)
        {
            return;
        }

        if (desiredDex > _appliedAwakenedDexterity)
        {
            var delta = desiredDex - _appliedAwakenedDexterity;
            _appliedAwakenedDexterity += await GohanFormStats.ApplyOwnedBonusAsync<DexterityPower>(
                choiceContext,
                Owner,
                delta,
                null);
        }
        else if (desiredDex < _appliedAwakenedDexterity)
        {
            var delta = _appliedAwakenedDexterity - desiredDex;
            _appliedAwakenedDexterity -= delta;
            await GohanFormStats.RollbackOwnedBonusAsync<DexterityPower>(Owner, delta);
        }
    }

    internal async Task ClearAwakeningBonusAsync()
    {
        var str = _appliedAwakenedStrength;
        var dex = _appliedAwakenedDexterity;
        _appliedAwakenedStrength = 0;
        _appliedAwakenedDexterity = 0;

        await GohanFormStats.RollbackOwnedBonusAsync<StrengthPower>(Owner, str);
        await GohanFormStats.RollbackOwnedBonusAsync<DexterityPower>(Owner, dex);
    }

    public override Task AfterCardExhausted(
        PlayerChoiceContext choiceContext,
        CardModel card,
        bool causedByEthereal)
    {
        if (card is GohanFear && card.Owner == Owner.Player)
        {
            GohanCombatPresentation.OnFearExhausted(Owner);
        }

        return Task.CompletedTask;
    }

    private (int Strength, int Dexterity) ResolveDesiredAwakeningBonus()
    {
        if (GohanFuture.IsActive(Owner) || !PotentialPower.IsAwakened(Owner) || GohanFormState.HasMajorTransform(Owner))
        {
            return (0, 0);
        }

        return GohanGrowth.GetAge(Owner.Player) switch
        {
            GohanAge.Namek => (GohanBalance.NamekAwakenStrength, GohanBalance.NamekAwakenDexterity),
            GohanAge.Cell => (GohanBalance.SuperSaiyan1Strength, GohanBalance.SuperSaiyan1Dexterity),
            _ => GohanGrowth.GetRoute(Owner.Player) switch
            {
                GohanRoute.Fighter => (GohanBalance.FighterSuperSaiyan2Strength, GohanBalance.FighterSuperSaiyan2Dexterity),
                GohanRoute.Scholar => (GohanBalance.ScholarAwakenStrength, GohanBalance.ScholarAwakenDexterity),
                _ => (GohanBalance.BalancedAwakenStrength, GohanBalance.BalancedAwakenDexterity),
            },
        };
    }

    private async Task CheckBeastThresholdAsync(GohanRagePower ragePower, decimal amount)
    {
        if (amount <= 0
            || ragePower.Amount < GohanBalance.BeastRageThreshold
            || HasGrantedBeastCard
            || GohanFormState.IsBeast(Owner)
            || !Owner.IsAlive
            || !CombatManager.Instance.IsInProgress)
        {
            return;
        }

        SetAmount(Amount | BitBeastCardGrantedThisCombat | BitBeastCardPending, silent: true);
        ragePower.MarkTriggered();
        await TryDeliverPendingCardsAsync();
    }

    private async Task TriggerNamekBurstAsync(PlayerChoiceContext choiceContext)
    {
        await PowerCmd.Apply<StrengthPower>(choiceContext, Owner, GohanBalance.NamekBurstStrength, Owner, null);
        if (!Owner.IsAlive || !CombatManager.Instance.IsInProgress)
        {
            return;
        }

        await PowerCmd.Apply<DexterityPower>(choiceContext, Owner, GohanBalance.NamekBurstDexterity, Owner, null);
        if (!Owner.IsAlive || !CombatManager.Instance.IsInProgress || Owner.Player == null || Owner.CombatState == null)
        {
            return;
        }

        // 满手时引擎会把牌塞进弃牌堆，先记下，等手里有空位再发。
        SetAmount(Amount | BitHeadbuttPending, silent: true);
        await TryDeliverPendingCardsAsync();
    }

    private async Task TriggerCellBurstAsync(PlayerChoiceContext choiceContext)
    {
        await PotentialPower.SpendAsync(choiceContext, Owner, BurstThresholdFor(Owner), null);
        if (!Owner.IsAlive || !CombatManager.Instance.IsInProgress)
        {
            return;
        }

        await GohanFormStats.ClearSupersededFormsAsync(
            Owner,
            removeCellSuperSaiyan2: false,
            removeUltimate: false);
        await PowerCmd.Apply<CellSuperSaiyan2Power>(choiceContext, Owner, 1m, Owner, null);

        if (!Owner.IsAlive || !CombatManager.Instance.IsInProgress)
        {
            return;
        }

        SetAmount(Amount | BitTorturePending, silent: true);
        await TryDeliverPendingCardsAsync();
    }

    private async Task TryDeliverPendingCardsAsync()
    {
        if (GohanFuture.IsActive(Owner))
        {
            return;
        }

        await TryDeliverOnePendingAsync<GohanAngryHeadbutt>(BitHeadbuttPending);
        await TryDeliverOnePendingAsync<GohanMakeYouSuffer>(BitTorturePending);
        await TryDeliverOnePendingAsync<GohanUltimateTransform>(BitUltimateCardPending);
        await TryDeliverOnePendingAsync<GohanBeastTransform>(BitBeastCardPending);
        await TryDeliverOnePendingAsync<GohanIsThatAll>(BitIsThatAllPending);
        await TryDeliverOnePendingAsync<GohanUltimateMasenko>(BitUltimateMasenkoPending);
    }

    private async Task TryDeliverOnePendingAsync<TCard>(int bit)
        where TCard : CardModel
    {
        var player = Owner.Player;
        if ((Amount & bit) == 0
            || player == null
            || Owner.CombatState == null
            || !Owner.IsAlive
            || !CombatManager.Instance.IsInProgress
            || PileType.Hand.GetPile(player).Cards.Count >= CardPile.MaxCardsInHand)
        {
            return;
        }

        SetAmount(Amount & ~bit, silent: true);
        var card = Owner.CombatState.CreateCard<TCard>(player);
        await CardPileCmd.AddGeneratedCardToCombat(card, PileType.Hand, player);
    }

    private static int ResolvePendingBit<TCard>()
        where TCard : CardModel
    {
        var type = typeof(TCard);
        if (type == typeof(GohanAngryHeadbutt)) return BitHeadbuttPending;
        if (type == typeof(GohanMakeYouSuffer)) return BitTorturePending;
        if (type == typeof(GohanUltimateTransform)) return BitUltimateCardPending;
        if (type == typeof(GohanBeastTransform)) return BitBeastCardPending;
        if (type == typeof(GohanIsThatAll)) return BitIsThatAllPending;
        if (type == typeof(GohanUltimateMasenko)) return BitUltimateMasenkoPending;
        return 0;
    }
}
