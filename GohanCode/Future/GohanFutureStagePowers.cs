using BaseLib.Abstracts;
using GohanMod.GohanCode.Cards;
using GohanMod.GohanCode.Future.Cards;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace GohanMod.GohanCode.Future;

/// <summary>
/// 未来悟饭三阶段能力基类（同时只保留一个阶段）：
/// 1) 三个阶段共用额外抽牌数；
/// 2) 监听失去生命获得决意，保命效果救回的致命一击也补结算；
/// 3) 统一拦截封禁牌与懦弱单面牌打出；
/// 4) 满手时暂存待发的阶段变身卡/终结技，腾出空位或下回合抽牌前补发；
/// 5) 进入战斗的新体系卡若已处于「最后的希望」则自动升级。
/// </summary>
public abstract class GohanFutureStagePower : CustomPowerModel
{
    protected const string StrengthKey = "Strength";
    protected const string DexterityKey = "Dexterity";
    protected const string DrawKey = "Draw";

    // 普通悬停（变身牌右侧）不注入 DynamicVars，这里补上数值
    public override MegaCrit.Sts2.Core.Localization.LocString Description
    {
        get
        {
            var loc = base.Description;
            foreach (var v in CanonicalVars)
            {
                loc.Add(v.Name, v.BaseValue);
            }
            return loc;
        }
    }

    private bool _pendingFatalResolve;
    private bool _stageCardQueued;

    public override PowerInstanceType InstanceType => PowerInstanceType.None;
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;

    public abstract GohanFutureStage Stage { get; }
    public abstract int StrengthBonus { get; }
    public abstract int DexterityBonus { get; }

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar(StrengthKey, StrengthBonus),
        new DynamicVar(DexterityKey, DexterityBonus),
        new DynamicVar(DrawKey, GohanBalance.FutureExtraDrawPerTurn),
    ];

    public override decimal ModifyHandDraw(Player player, decimal count) =>
        player == Owner.Player ? count + GohanBalance.FutureExtraDrawPerTurn : count;

    public override bool ShouldPlay(CardModel card, AutoPlayType autoPlayType)
    {
        if (card.Owner != Owner.Player)
        {
            return true;
        }

        if (GohanFuture.IsBanned(card))
        {
            return false;
        }

        // 仅拦单面懦弱牌；双态牌在未来悟饭下固定按觉醒面打出，不能按懦弱面拦掉。
        return card is not GohanCard { CardKind: GohanCardKind.Timid };
    }

    public override Task AfterCardEnteredCombat(CardModel card)
    {
        if (card.Owner == Owner.Player)
        {
            GohanFuture.UpgradeFeatureCardIfLastHope(card);
        }

        return Task.CompletedTask;
    }

    public override async Task AfterCurrentHpChanged(Creature creature, decimal delta)
    {
        if (creature != Owner || !CombatManager.Instance.IsInProgress)
        {
            return;
        }

        if (delta < 0)
        {
            if (Owner.IsAlive)
            {
                await ResolvePower.AddAsync(
                    new ThrowingPlayerChoiceContext(),
                    Owner,
                    GohanBalance.FutureResolvePerHpLoss,
                    null);
            }
            else
            {
                // 致命伤害瞬间不给尸体加能力；若「还不能倒下」或瓶中精灵等救回血量，在下方 delta > 0 时补记这 1 层。
                _pendingFatalResolve = true;
            }

            return;
        }

        if (delta > 0 && _pendingFatalResolve && Owner.IsAlive)
        {
            _pendingFatalResolve = false;
            await ResolvePower.AddAsync(
                new ThrowingPlayerChoiceContext(),
                Owner,
                GohanBalance.FutureResolvePerHpLoss,
                null);
        }
    }

    public override async Task AfterPowerAmountChanged(
        PlayerChoiceContext choiceContext,
        PowerModel power,
        decimal amount,
        Creature applier,
        CardModel cardSource)
    {
        if (power is ResolvePower && power.Owner == Owner && amount > 0)
        {
            await CheckResolveThresholdAsync();
        }
    }

    public override async Task BeforeHandDraw(
        Player player,
        PlayerChoiceContext choiceContext,
        ICombatState combatState)
    {
        if (player == Owner.Player)
        {
            await TryDeliverQueuedStageCardAsync();
        }
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Card.Owner == Owner.Player)
        {
            await TryDeliverQueuedStageCardAsync();
        }
    }

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player == Owner.Player)
        {
            await TryDeliverQueuedStageCardAsync();
        }
    }

    protected virtual Task CheckResolveThresholdAsync() => Task.CompletedTask;

    protected virtual CardModel CreateQueuedStageCard(ICombatState combatState, Player player) => null;

    protected async Task QueueAndTryDeliverStageCardAsync()
    {
        _stageCardQueued = true;
        await TryDeliverQueuedStageCardAsync();
    }

    protected async Task TryDeliverQueuedStageCardAsync()
    {
        var player = Owner.Player;
        var combatState = Owner.CombatState;
        if (!_stageCardQueued
            || player == null
            || combatState == null
            || !Owner.IsAlive
            || !CombatManager.Instance.IsInProgress
            || PileType.Hand.GetPile(player).Cards.Count >= CardPile.MaxCardsInHand)
        {
            return;
        }

        var card = CreateQueuedStageCard(combatState, player);
        if (card == null)
        {
            _stageCardQueued = false;
            return;
        }

        _stageCardQueued = false;
        await CardPileCmd.AddGeneratedCardToCombat(card, PileType.Hand, player);
    }
}

/// <summary>一阶：未来悟饭（独臂）。+1 力 / -1 敏，每回合多抽 1；决意 ≥ 6 时手牌获得「觉悟」。</summary>
public sealed class GohanFutureBasePower : GohanFutureStagePower
{
    private const string ThresholdKey = "Threshold";
    private bool _awakeningGranted;

    public override GohanFutureStage Stage => GohanFutureStage.Base;
    public override int StrengthBonus => GohanBalance.FutureBaseStrength;
    public override int DexterityBonus => GohanBalance.FutureBaseDexterity;

    public override string CustomPackedIconPath =>
        GohanAssets.PowerIconOrFallback("future_base", GohanAssets.PowerIcon("unyielding"));

    public override string CustomBigIconPath =>
        GohanAssets.PowerBigIconOrFallback("future_base", GohanAssets.PowerBigIcon("unyielding"));

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar(StrengthKey, StrengthBonus),
        new DynamicVar(DexterityKey, DexterityBonus),
        new DynamicVar(DrawKey, GohanBalance.FutureExtraDrawPerTurn),
        new DynamicVar(ThresholdKey, GohanBalance.FutureSuperSaiyanResolveThreshold),
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromPower<StrengthPower>(),
        HoverTipFactory.FromPower<DexterityPower>(),
        HoverTipFactory.FromPower<ResolvePower>(),
    ];

    public override Task AfterApplied(Creature applier, CardModel cardSource) =>
        CheckResolveThresholdAsync();

    protected override async Task CheckResolveThresholdAsync()
    {
        if (_awakeningGranted
            || !Owner.IsAlive
            || !CombatManager.Instance.IsInProgress
            || ResolvePower.Get(Owner) < GohanBalance.FutureSuperSaiyanResolveThreshold)
        {
            return;
        }

        _awakeningGranted = true;
        Flash();
        await QueueAndTryDeliverStageCardAsync();
    }

    protected override CardModel CreateQueuedStageCard(ICombatState combatState, Player player) =>
        combatState.CreateCard<GohanFutureAwakening>(player);
}

/// <summary>二阶：未来超一。+4 力 / +2 敏，每回合多抽 1，回合开始获得等于决意层数的格挡；决意 ≥ 15 时给「最后的希望」。</summary>
public sealed class GohanFutureSuperSaiyanPower : GohanFutureStagePower
{
    private const string ThresholdKey = "Threshold";
    private bool _lastHopeGranted;

    public override GohanFutureStage Stage => GohanFutureStage.SuperSaiyan;
    public override int StrengthBonus => GohanBalance.FutureSuperSaiyanStrength;
    public override int DexterityBonus => GohanBalance.FutureSuperSaiyanDexterity;

    public override string CustomPackedIconPath =>
        GohanAssets.PowerIconOrFallback("future_super_saiyan", ModelDb.Power<StrengthPower>().PackedIconPath);

    public override string CustomBigIconPath =>
        GohanAssets.PowerBigIconOrFallback("future_super_saiyan", ModelDb.Power<StrengthPower>().ResolvedBigIconPath);

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar(StrengthKey, StrengthBonus),
        new DynamicVar(DexterityKey, DexterityBonus),
        new DynamicVar(DrawKey, GohanBalance.FutureExtraDrawPerTurn),
        new DynamicVar(ThresholdKey, GohanBalance.FutureLastHopeResolveThreshold),
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromPower<StrengthPower>(),
        HoverTipFactory.FromPower<DexterityPower>(),
        HoverTipFactory.FromPower<ResolvePower>(),
        HoverTipFactory.Static(StaticHoverTip.Block),
    ];

    public override Task AfterApplied(Creature applier, CardModel cardSource) =>
        CheckResolveThresholdAsync();

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        await base.AfterPlayerTurnStart(choiceContext, player);
        if (player != Owner.Player || !Owner.IsAlive || !CombatManager.Instance.IsInProgress)
        {
            return;
        }

        var resolve = ResolvePower.Get(Owner);
        if (resolve > 0)
        {
            Flash();
            await CreatureCmd.GainBlock(Owner, resolve, ValueProp.Unpowered, null);
        }
    }

    protected override async Task CheckResolveThresholdAsync()
    {
        if (_lastHopeGranted
            || !Owner.IsAlive
            || !CombatManager.Instance.IsInProgress
            || ResolvePower.Get(Owner) < GohanBalance.FutureLastHopeResolveThreshold)
        {
            return;
        }

        _lastHopeGranted = true;
        Flash();
        await QueueAndTryDeliverStageCardAsync();
    }

    protected override CardModel CreateQueuedStageCard(ICombatState combatState, Player player) =>
        combatState.CreateCard<GohanFutureLastHope>(player);
}

/// <summary>三阶：最后的希望。+8 力 / +3 敏，每回合多抽 1，立刻及每回合开始获得 6 点活力，体系卡全部升级。</summary>
public sealed class GohanFutureLastHopePower : GohanFutureStagePower
{
    private const string VigorKey = "Vigor";

    public override GohanFutureStage Stage => GohanFutureStage.LastHope;
    public override int StrengthBonus => GohanBalance.FutureLastHopeStrength;
    public override int DexterityBonus => GohanBalance.FutureLastHopeDexterity;

    public override string CustomPackedIconPath =>
        GohanAssets.PowerIconOrFallback("future_last_hope", ModelDb.Power<VigorPower>().PackedIconPath);

    public override string CustomBigIconPath =>
        GohanAssets.PowerBigIconOrFallback("future_last_hope", ModelDb.Power<VigorPower>().ResolvedBigIconPath);

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar(StrengthKey, StrengthBonus),
        new DynamicVar(DexterityKey, DexterityBonus),
        new DynamicVar(DrawKey, GohanBalance.FutureExtraDrawPerTurn),
        new DynamicVar(VigorKey, GohanBalance.FutureLastHopeVigorPerTurn),
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromPower<StrengthPower>(),
        HoverTipFactory.FromPower<DexterityPower>(),
        HoverTipFactory.FromPower<VigorPower>(),
    ];

    public override async Task AfterApplied(Creature applier, CardModel cardSource)
    {
        if (!Owner.IsAlive || !CombatManager.Instance.IsInProgress)
        {
            return;
        }

        // 进入「最后的希望」当回合立刻获得 6 点活力，之后每回合开始照常发放。
        await PowerCmd.Apply<VigorPower>(
            new ThrowingPlayerChoiceContext(),
            Owner,
            GohanBalance.FutureLastHopeVigorPerTurn,
            Owner,
            cardSource);
    }

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        await base.AfterPlayerTurnStart(choiceContext, player);
        if (player != Owner.Player || !Owner.IsAlive || !CombatManager.Instance.IsInProgress)
        {
            return;
        }

        Flash();
        await PowerCmd.Apply<VigorPower>(choiceContext, Owner, GohanBalance.FutureLastHopeVigorPerTurn, Owner, null);
    }

    internal Task DeliverOrQueueFinisherAsync() => QueueAndTryDeliverStageCardAsync();

    protected override CardModel CreateQueuedStageCard(ICombatState combatState, Player player) =>
        combatState.CreateCard<GohanFutureHopeToYou>(player);
}
