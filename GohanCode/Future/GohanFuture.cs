using GohanMod.GohanCode.Cards.Ancient;
using GohanMod.GohanCode.Cards.Token;
using GohanMod.GohanCode.Forms;
using GohanMod.GohanCode.Future.Cards;
using GohanMod.GohanCode.Growth;
using GohanMod.GohanCode.Potential;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.ValueProps;

namespace GohanMod.GohanCode.Future;

/// <summary>
/// 时光机的同步动作 GohanFutureEnterAction 调用 EnterAsync，收回原形态、清空并封印潜力，进入未来阶段。
/// 阶段 Power 监听决意并发放变身牌。门槛、属性和衍生牌数值在 GohanBalance 的未来悟饭段。
/// </summary>
public static class GohanFuture
{
    private static readonly Action<AttackCommand, ValueProp> SetAttackDamageProps =
        AccessTools.PropertySetter(typeof(AttackCommand), nameof(AttackCommand.DamageProps))
            .CreateDelegate<Action<AttackCommand, ValueProp>>();

    private static readonly HashSet<Type> BannedCards =
    [
        typeof(GohanUltimateTransform),
        typeof(GohanBeastTransform),
        typeof(GohanTransformSaiyaman),
        typeof(GohanHandsOffPan),
        typeof(GohanSummonGoten),
        typeof(GohanAngryHeadbutt),
        typeof(GohanMakeYouSuffer),
        typeof(GohanIsThatAll),
        typeof(GohanUltimateMasenko),
    ];

    public static bool IsActive(Creature creature) =>
        creature != null && creature.Powers.Any(static p => p is GohanFutureStagePower);

    /// <summary>返回表现层与逻辑共用的未来悟饭当前阶段；未激活返回 <see cref="GohanFutureStage.None"/>。</summary>
    public static GohanFutureStage GetStage(Creature creature) =>
        creature?.Powers.OfType<GohanFutureStagePower>().LastOrDefault()?.Stage ?? GohanFutureStage.None;

    public static bool IsBanned(CardModel card) =>
        card != null && BannedCards.Contains(card.GetType());

    /// <summary>进入未来悟饭时加入抽牌堆的 5 张基础体系卡（进入「最后的希望」时全部升级）。</summary>
    public static bool IsFeatureCard(CardModel card) =>
        card is GohanFutureFightInRain
            or GohanFutureTrainTrunks
            or GohanFutureCoverRetreat
            or GohanFutureCannotFallYet
            or GohanFutureOneArmMasenko;

    /// <summary>
    /// 激活时光机后进入未来悟饭一阶（独臂）：
    /// 收回所有旧形态加成、封印并清零潜力、挂一阶能力并在抽牌堆随机加入 5 张体系卡。
    /// 已在场的悟天不受影响。
    /// </summary>
    public static async Task EnterAsync(Player player)
    {
        if (player == null || !CombatManager.Instance.IsInProgress)
        {
            return;
        }

        var creature = player.Creature;
        if (!creature.IsAlive || IsActive(creature))
        {
            return;
        }

        await GohanFormStats.ClearSupersededFormsAsync(
            creature,
            removeCellSuperSaiyan2: true,
            removeUltimate: true,
            removeBeast: true,
            removeSaiyamanSuit: true);
        // 成年路线被动在未来形态里全关：收回锻炼线开场的力敏，其余被动由各处判 IsActive 跳过。
        if (GohanGrowth.GetRoute(player) == GohanRoute.Fighter)
        {
            await GohanFormStats.RollbackOwnedBonusAsync<StrengthPower>(creature, GohanBalance.FighterStartStrength);
            await GohanFormStats.RollbackOwnedBonusAsync<DexterityPower>(creature, GohanBalance.FighterStartDexterity);
        }

        if (!creature.IsAlive || !CombatManager.Instance.IsInProgress)
        {
            return;
        }

        // 先挂一阶能力再清潜力，避免清零潜力时触发常规的觉醒→懦弱状态切换监听器。
        await SetStageAsync<GohanFutureBasePower>(creature);
        if (!creature.IsAlive || !CombatManager.Instance.IsInProgress)
        {
            return;
        }

        if (creature.HasPower<PotentialPower>())
        {
            await PowerCmd.Remove<PotentialPower>(creature);
        }

        var combatState = creature.CombatState;
        if (combatState == null || !creature.IsAlive || !CombatManager.Instance.IsInProgress)
        {
            return;
        }

        CardModel[] featureCards =
        [
            combatState.CreateCard<GohanFutureFightInRain>(player),
            combatState.CreateCard<GohanFutureTrainTrunks>(player),
            combatState.CreateCard<GohanFutureCoverRetreat>(player),
            combatState.CreateCard<GohanFutureCannotFallYet>(player),
            combatState.CreateCard<GohanFutureOneArmMasenko>(player),
        ];
        await CardPileCmd.AddGeneratedCardsToCombat(featureCards, PileType.Draw, player, CardPilePosition.Random);
    }

    /// <summary>
    /// 切换未来悟饭阶段：先挂新阶段再删旧阶段，避免刷新间隙落回 None；力/敏只补净差值且负值绕过神器拦截。
    /// </summary>
    public static async Task SetStageAsync<TStage>(Creature creature)
        where TStage : GohanFutureStagePower
    {
        if (creature == null || !creature.IsAlive || !CombatManager.Instance.IsInProgress)
        {
            return;
        }

        var previous = creature.Powers.OfType<GohanFutureStagePower>().ToList();
        if (previous.Count == 1 && previous[0] is TStage)
        {
            return;
        }

        var oldStrength = previous.Sum(static p => p.StrengthBonus);
        var oldDexterity = previous.Sum(static p => p.DexterityBonus);

        var ctx = new ThrowingPlayerChoiceContext();
        var next = await PowerCmd.Apply<TStage>(ctx, creature, 1m, creature, null);
        if (next == null)
        {
            return;
        }

        foreach (var old in previous)
        {
            if (old != next)
            {
                await PowerCmd.Remove(old);
            }
        }

        if (!creature.IsAlive || !CombatManager.Instance.IsInProgress)
        {
            return;
        }

        var strengthDelta = next.StrengthBonus - oldStrength;
        var dexterityDelta = next.DexterityBonus - oldDexterity;
        await GohanFormStats.ApplySignedBonusAsync<StrengthPower>(ctx, creature, strengthDelta);
        await GohanFormStats.ApplySignedBonusAsync<DexterityPower>(ctx, creature, dexterityDelta);
    }

    public static Task TransitionToSuperSaiyanAsync(Creature creature) =>
        SetStageAsync<GohanFutureSuperSaiyanPower>(creature);

    public static async Task TransitionToLastHopeAsync(Creature creature)
    {
        if (creature == null || !creature.IsAlive || !CombatManager.Instance.IsInProgress)
        {
            return;
        }

        await SetStageAsync<GohanFutureLastHopePower>(creature);
        if (!creature.IsAlive || !CombatManager.Instance.IsInProgress)
        {
            return;
        }

        var player = creature.Player;
        if (player == null)
        {
            return;
        }

        foreach (var card in CardPile.GetCards(player, PileType.Draw, PileType.Hand, PileType.Discard).ToList())
        {
            UpgradeFeatureCardIfLastHope(card);
        }

        if (creature.GetPower<GohanFutureLastHopePower>() is { } lastHope)
        {
            await lastHope.DeliverOrQueueFinisherAsync();
        }
    }

    public static void UpgradeFeatureCardIfLastHope(CardModel card)
    {
        if (!IsFeatureCard(card) || !card.IsUpgradable || card.Owner == null)
        {
            return;
        }

        if (GetStage(card.Owner.Creature) == GohanFutureStage.LastHope)
        {
            CardCmd.Upgrade(card, CardPreviewStyle.None);
        }
    }

    /// <summary>控制台调试入口：战斗中直接进入未来悟饭的指定阶段。</summary>
    public static async Task DebugEnterStageAsync(Player player, GohanFutureStage targetStage)
    {
        if (player == null || !CombatManager.Instance.IsInProgress || !player.Creature.IsAlive)
        {
            return;
        }

        if (!IsActive(player.Creature))
        {
            await EnterAsync(player);
        }

        if (targetStage == GohanFutureStage.SuperSaiyan)
        {
            await TransitionToSuperSaiyanAsync(player.Creature);
        }
        else if (targetStage == GohanFutureStage.LastHope)
        {
            await TransitionToLastHopeAsync(player.Creature);
        }
    }

    /// <summary>
    /// 引擎 AttackCommand 默认 DamageProps=ValueProp.Move 且未暴露 Unblockable 构建方法；
    /// 保留 AttackCommand 流程可确保力量、活力消耗、超巨化等攻击钩子正常触发，同时真正无视且不清除敌人格挡。
    /// </summary>
    internal static AttackCommand WithUnblockable(this AttackCommand command)
    {
        SetAttackDamageProps(command, command.DamageProps | ValueProp.Unblockable);
        return command;
    }
}
