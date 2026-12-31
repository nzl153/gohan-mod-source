using System.Reflection;
using BaseLib.Utils;
using GohanMod.GohanCode.Character;
using GohanMod.GohanCode.Presentation;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Nodes.Screens;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Nodes.Screens.Overlays;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;

namespace GohanMod.GohanCode.Growth;

/// <summary>
/// GohanRunHooks.AfterCombatVictory 记录成长进度，奖励页的学习 / 锻炼选项更新属性并重判路线。
/// 数据跟随 Player 存档和联机同步。进度、属性和路线门槛在 GohanBalance 的成长段。
/// </summary>
public static class GohanGrowth
{
    private static readonly SavedSpireField<Player, int> StudyField = new(() => 0, "gohan_study");
    private static readonly SavedSpireField<Player, int> TrainField = new(() => 0, "gohan_train");
    private static readonly SavedSpireField<Player, int> AgeField = new(() => (int)GohanAge.Namek, "gohan_age");
    private static readonly SavedSpireField<Player, int> RouteField = new(() => (int)GohanRoute.None, "gohan_route");
    private static readonly SavedSpireField<Player, int> GrowthProgressField = new(() => 0, "gohan_growth_progress");
    private static readonly SavedSpireField<Player, int> PendingGrowthChecksField = new(() => 0, "gohan_pending_growth_checks");
    private static readonly SavedSpireField<Player, int> PendingStudyEnergyField = new(() => 0, "gohan_pending_study_energy");
    private static readonly SavedSpireField<Player, int> PendingTrainStrengthField = new(() => 0, "gohan_pending_train_strength");
    private static readonly SavedSpireField<Player, int> PendingChoiceField = new(() => 0, "gohan_pending_choice");
    private static readonly SavedSpireField<Player, int> LastGrowthActField = new(() => -1, "gohan_last_growth_act");
    private static readonly SavedSpireField<Player, int> ElderKaiField = new(() => 0, "gohan_elder_kai");
    // 本次战后两个选项展示的随机收益；下次抽取时排除同侧上次展示的那个。PendingBonus 是选了还没进战斗的那个。
    private static readonly SavedSpireField<Player, int> StudyOfferField = new(() => 0, "gohan_study_offer");
    private static readonly SavedSpireField<Player, int> TrainOfferField = new(() => 0, "gohan_train_offer");
    private static readonly SavedSpireField<Player, int> BonusRollField = new(() => 0, "gohan_bonus_rolls");
    private static readonly SavedSpireField<Player, int> PendingBonusField = new(() => 0, "gohan_pending_bonus");

    private static readonly GohanGrowthBonus[] StudyBonuses =
        [GohanGrowthBonus.Prep, GohanGrowthBonus.Reading, GohanGrowthBonus.Insight, GohanGrowthBonus.Solve];

    private static readonly GohanGrowthBonus[] TrainBonuses =
        [GohanGrowthBonus.Strength, GohanGrowthBonus.Reflex, GohanGrowthBonus.Sparring, GohanGrowthBonus.Potential];

    private static readonly MethodInfo TryEnableProceedButtonMethod =
        AccessTools.Method(typeof(NRewardsScreen), "TryEnableProceedButton");

    public static bool IsGohan(Player player) => player?.Character is Gohan;

    public static int GetBaseStudy(Player player) => player == null ? 0 : StudyField.Get(player);

    public static int GetStudy(Player player) => GetBaseStudy(player);

    public static int GetTrain(Player player) => player == null ? 0 : TrainField.Get(player);

    public static int GetGrowthProgress(Player player) => player == null ? 0 : GrowthProgressField.Get(player);

    public static int GetPendingGrowthChecks(Player player) => player == null ? 0 : PendingGrowthChecksField.Get(player);

    public static GohanAge GetAge(Player player) =>
        player == null ? GohanAge.Namek : (GohanAge)AgeField.Get(player);

    public static GohanRoute GetRoute(Player player) =>
        player == null ? GohanRoute.None : (GohanRoute)RouteField.Get(player);

    public static int GetStudyScalingBonus(Player player) =>
        GetStudy(player) / GohanBalance.StudyScalingDivisor;

    public static int GetTrainScalingBonus(Player player) =>
        GetTrain(player) / GohanBalance.TrainScalingDivisor;

    /// <summary>学识提供的能量上限由当前学识实时派生。</summary>
    public static int GetStudyMaxEnergyBonus(Player player) =>
        GetStudy(player) / GohanBalance.StudyPerMaxEnergy;

    public static bool HasPendingChoice(Player player) =>
        player != null && PendingChoiceField.Get(player) > 0;

    public static bool AnyPendingChoice(IRunState runState) =>
        runState != null && runState.Players.Any(p => IsGohan(p) && HasPendingChoice(p));

    public static GohanRoute EvaluateRoute(int study, int train)
    {
        var diff = study - train;
        if (diff > GohanBalance.RouteDiffThreshold)
        {
            return GohanRoute.Scholar;
        }

        if (diff < -GohanBalance.RouteDiffThreshold)
        {
            return GohanRoute.Fighter;
        }

        return GohanRoute.Balanced;
    }

    internal static bool HasReachedGrowthLimit(Player player, int actIndex) =>
        LastGrowthActField.Get(player) == actIndex;

    /// <summary>每幕最多长大一次，本幕已触发过长大，后面的精英 / Boss 不再累计进度。</summary>
    public static void RecordCombatVictoryProgress(Player player, RoomType roomType, int actIndex)
    {
        if (HasReachedGrowthLimit(player, actIndex))
        {
            return;
        }

        var delta = roomType switch
        {
            RoomType.Elite => GohanBalance.EliteGrowthProgress,
            RoomType.Boss => GohanBalance.BossGrowthProgress,
            _ => 0,
        };

        if (delta <= 0)
        {
            return;
        }

        var progress = GrowthProgressField.Get(player) + delta;
        if (progress < GohanBalance.GrowthProgressPerStage)
        {
            GrowthProgressField.Set(player, progress);
            return;
        }

        GrowthProgressField.Set(player, 0);
        LastGrowthActField.Set(player, actIndex);
        PendingGrowthChecksField.Set(player, PendingGrowthChecksField.Get(player) + 1);
    }

    public static void MarkPendingChoice(Player player)
    {
        PendingChoiceField.Set(player, 1);
    }

    /// <summary>
    /// 战斗胜利后为学习、锻炼各抽一个临时收益存进存档，奖励页开关、读档都只读这里。
    /// 用本局种子 + 玩家位 + 抽取次数派生独立的 Rng，不动其他随机序列；同侧不连续出现上次展示的那个。
    /// </summary>
    public static void RollGrowthOffers(Player player)
    {
        var roll = BonusRollField.Get(player);
        BonusRollField.Set(player, roll + 1);
        var rng = new Rng(player, player.Character.Id, (ulong)roll);
        StudyOfferField.Set(player, (int)RollOffer(rng, StudyBonuses, (GohanGrowthBonus)StudyOfferField.Get(player)));
        TrainOfferField.Set(player, (int)RollOffer(rng, TrainBonuses, (GohanGrowthBonus)TrainOfferField.Get(player)));
    }

    private static GohanGrowthBonus RollOffer(Rng rng, GohanGrowthBonus[] pool, GohanGrowthBonus last)
    {
        var options = pool.Where(b => b != last).ToList();
        return options[rng.NextInt(options.Count)];
    }

    // 旧存档停在奖励页时还没抽过，按原来的固定收益算。
    public static GohanGrowthBonus GetStudyOffer(Player player) =>
        StudyOfferField.Get(player) > 0 ? (GohanGrowthBonus)StudyOfferField.Get(player) : GohanGrowthBonus.Prep;

    public static GohanGrowthBonus GetTrainOffer(Player player) =>
        TrainOfferField.Get(player) > 0 ? (GohanGrowthBonus)TrainOfferField.Get(player) : GohanGrowthBonus.Strength;

    /// <summary>已选、等下一场战斗生效的临时收益（含旧存档里的学习能量 / 锻炼力量），给帽子悬浮框显示。</summary>
    public static GohanGrowthBonus GetPendingBonus(Player player)
    {
        if (player == null)
        {
            return GohanGrowthBonus.None;
        }

        if (PendingBonusField.Get(player) > 0)
        {
            return (GohanGrowthBonus)PendingBonusField.Get(player);
        }

        if (PendingStudyEnergyField.Get(player) > 0)
        {
            return GohanGrowthBonus.Prep;
        }

        return PendingTrainStrengthField.Get(player) > 0 ? GohanGrowthBonus.Strength : GohanGrowthBonus.None;
    }

    public static GohanGrowthBonus ConsumePendingBonus(Player player)
    {
        var bonus = (GohanGrowthBonus)PendingBonusField.Get(player);
        if (bonus != GohanGrowthBonus.None)
        {
            PendingBonusField.Set(player, 0);
        }

        return bonus;
    }

    public static async Task ApplyStudyChoiceAsync(Player player)
    {
        StudyField.Set(player, GetBaseStudy(player) + GohanBalance.StudyGainPerChoice * GrowthMultiplier(player));
        PendingBonusField.Set(player, (int)GetStudyOffer(player));
        await CompletePostCombatChoiceAsync(player);
    }

    public static async Task ApplyTrainChoiceAsync(Player player)
    {
        TrainField.Set(player, GetTrain(player) + GohanBalance.TrainGainPerChoice * GrowthMultiplier(player));
        PendingBonusField.Set(player, (int)GetTrainOffer(player));
        await CreatureCmd.GainMaxHp(player.Creature, GohanBalance.TrainMaxHpGain);
        await CompletePostCombatChoiceAsync(player);
    }

    // 比克的试炼二档：精英和 Boss 战后这一次选择的学识 / 锻炼翻倍（只翻属性点，生命上限和临时收益不翻）。
    private static int GrowthMultiplier(Player player) => Trial.GohanWeightedCape.ConsumeDoubleGrowth(player) ? 2 : 1;

    /// <summary>战斗中直接加学识（满分答卷击杀奖励）。路线留到下次战后选择时再重判，免得战斗中途换路线。</summary>
    public static void AddStudyFromCombat(Player player, int amount)
    {
        if (player != null && amount > 0)
        {
            StudyField.Set(player, GetBaseStudy(player) + amount);
        }
    }

    /// <summary>事件 / 遗物在战斗外加学识或锻炼。路线同样留到下次战后选择时重判。</summary>
    public static void AddStudy(Player player, int amount)
    {
        if (player != null && amount > 0)
        {
            StudyField.Set(player, GetBaseStudy(player) + amount);
        }
    }

    public static void AddTrain(Player player, int amount)
    {
        if (player != null && amount > 0)
        {
            TrainField.Set(player, GetTrain(player) + amount);
        }
    }

    /// <summary>老界王神的仪式：之后每场战斗开局额外获得的潜力。</summary>
    public static int GetElderKaiPotential(Player player) => player == null ? 0 : ElderKaiField.Get(player);

    public static void GrantElderKai(Player player, int amount) => ElderKaiField.Set(player, GetElderKaiPotential(player) + amount);

    // 下面两个只消化旧版本存档里已选未生效的锻炼力量 / 学习能量，新的选择一律走 PendingBonus。
    public static int ConsumePendingTrainStrength(Player player)
    {
        var bonus = PendingTrainStrengthField.Get(player);
        if (bonus > 0)
        {
            PendingTrainStrengthField.Set(player, 0);
        }

        return bonus;
    }

    public static int ConsumePendingStudyEnergy(Player player)
    {
        var bonus = PendingStudyEnergyField.Get(player);
        if (bonus > 0)
        {
            PendingStudyEnergyField.Set(player, 0);
        }

        return bonus;
    }

    public static async Task ResolvePendingGrowthAsync(Player player)
    {
        var checks = PendingGrowthChecksField.Get(player);
        if (checks <= 0)
        {
            return;
        }

        PendingGrowthChecksField.Set(player, 0);
        var age = GetAge(player);
        var oldAge = age;
        var oldRoute = GetRoute(player);
        for (var i = 0; i < checks; i++)
        {
            if (age < GohanAge.Adult)
            {
                age++;
                AgeField.Set(player, (int)age);
                await CreatureCmd.GainMaxHp(player.Creature, GohanBalance.GrowUpMaxHpGain);
                if (age == GohanAge.Adult)
                {
                    RouteField.Set(player, (int)EvaluateRoute(GetBaseStudy(player), GetTrain(player)));
                }
            }
            else
            {
                // 成年后每次满足长大条件仍重新判定路线，年龄不再变。
                RouteField.Set(player, (int)EvaluateRoute(GetBaseStudy(player), GetTrain(player)));
            }
        }

        var route = GetRoute(player);
        if ((age != oldAge || route != oldRoute) && LocalContext.IsMe(player))
        {
            GohanGrowthCaption.Show(age, route, age != oldAge);
        }
    }

    /// <summary>
    /// 进入新房间时的兜底清理（例如控制台跳房或跳过无奖励战斗时），确保不残留卡锁状态。
    /// </summary>
    public static async Task FlushOnRoomEnteredAsync(IRunState runState)
    {
        if (runState == null)
        {
            return;
        }

        foreach (var player in runState.Players)
        {
            if (!IsGohan(player))
            {
                continue;
            }

            if (HasPendingChoice(player))
            {
                PendingChoiceField.Set(player, 0);
            }

            await ResolvePendingGrowthAsync(player);
        }
    }

    public static void DebugSetAge(Player player, GohanAge age)
    {
        AgeField.Set(player, (int)age);
        RecalculateRouteForAge(player, age);
    }

    public static void DebugSetStudy(Player player, int value)
    {
        StudyField.Set(player, Math.Max(0, value));
        RecalculateRouteForAge(player, GetAge(player));
    }

    public static void DebugSetTrain(Player player, int value)
    {
        TrainField.Set(player, Math.Max(0, value));
        RecalculateRouteForAge(player, GetAge(player));
    }

    private static void RecalculateRouteForAge(Player player, GohanAge age)
    {
        var route = age == GohanAge.Adult
            ? EvaluateRoute(GetBaseStudy(player), GetTrain(player))
            : GohanRoute.None;
        RouteField.Set(player, (int)route);
    }

    // 成年后每次选完学习/锻炼都按当前差值重判路线；±阈值之间是中间态，天然有缓冲不会来回跳。
    private static void RefreshAdultRoute(Player player)
    {
        if (GetAge(player) != GohanAge.Adult)
        {
            return;
        }

        var oldRoute = GetRoute(player);
        var route = EvaluateRoute(GetBaseStudy(player), GetTrain(player));
        if (route == oldRoute)
        {
            return;
        }

        RouteField.Set(player, (int)route);
        if (LocalContext.IsMe(player))
        {
            GohanGrowthCaption.Show(GohanAge.Adult, route, grewUp: false);
        }
    }

    private static async Task CompletePostCombatChoiceAsync(Player player)
    {
        PendingChoiceField.Set(player, 0);
        await ResolvePendingGrowthAsync(player);
        RefreshAdultRoute(player);

        // 本房所有悟饭都完成二选一后，同步解锁地图通行与（联机队友视角下可能仍开着的）奖励页继续按钮。
        var runState = player.RunState;
        if (runState != null && !AnyPendingChoice(runState))
        {
            NMapScreen.Instance?.SetTravelEnabled(true);
            if (NOverlayStack.Instance?.Peek() is NRewardsScreen rewardsScreen)
            {
                TryEnableProceedButtonMethod?.Invoke(rewardsScreen, Array.Empty<object>());
            }
        }
    }
}
