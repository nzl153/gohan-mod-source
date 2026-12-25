#nullable enable
#if STS2_BETA
using System.Reflection;
using System.Reflection.Emit;
#else
using Godot;
using MegaCrit.Sts2.Core.Assets;
using MegaCrit.Sts2.Core.Helpers;
#endif
using GohanMod.GohanCode.Monsters.Act4;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
#if !STS2_BETA
using MegaCrit.Sts2.Core.Models.Singleton;
#endif

namespace GohanMod.GohanCode.Acts;

[HarmonyPatch(typeof(MultiplayerScalingModel), nameof(MultiplayerScalingModel.GetMultiplayerScaling))]
internal static class GohanActFourScalingPatch
{
    private static bool Prefix(EncounterModel? encounter, int actIndex, ref decimal __result)
    {
        // 原版系数只接受前三幕索引。第四幕沿用第三幕 Boss 系数。
        if (actIndex != GohanActFour.ActIndex ||
            (encounter is not ActFourBossEncounter && RunManager.Instance.DebugOnlyGetState()?.Act is not GohanActFour))
        {
            return true;
        }

        __result = GohanBalance.ActFourMultiplayerScaling;
        return false;
    }
}

[HarmonyPatch(typeof(RunManager), "CreateRoom")]
internal static class GohanActFourEncounterPatch
{
    private static void Prefix(RunManager __instance, RoomType roomType, ref AbstractModel? model)
    {
        if (roomType == RoomType.Monster && model == null && __instance.DebugOnlyGetState() is { } state)
        {
            model = GohanActFour.GetIntermediateBoss(state.Act, state.CurrentMapPoint)?.ToMutable();
        }
    }
}

// 测试版拆出了 Async 版，同步版只是转调它，无奖励战斗直接调 Async 版
#if STS2_BETA
[HarmonyPatch(typeof(RunManager), nameof(RunManager.ProceedFromTerminalRewardsScreenAsync))]
#else
[HarmonyPatch(typeof(RunManager), nameof(RunManager.ProceedFromTerminalRewardsScreen))]
#endif
internal static class GohanActFourFinalBossProceedPatch
{
    // 只有地图终点的弗利萨需要换幕。事件内的无奖励 Boss（如贝吉塔的沙鲁）要让原版恢复父事件。
    private static bool Prefix(RunManager __instance, ref System.Threading.Tasks.Task __result)
    {
        if (__instance.DebugOnlyGetState() is not { Act: GohanActFour, CurrentRoomCount: 1 } state
            || state.CurrentRoom is not CombatRoom { Encounter.ShouldGiveRewards: false } room
            || room.ModelId != state.Act.BossEncounter.Id)
        {
            return true;
        }

        __instance.ActChangeSynchronizer.SetLocalPlayerReady();
        __result = System.Threading.Tasks.Task.CompletedTask;
        return false;
    }
}

[HarmonyPatch(typeof(RewardsSet), "GenerateRewardsFor")]
internal static class GohanActFourRewardsPatch
{
    private static bool Prefix(Player player, AbstractRoom room, ref List<Reward> __result)
    {
        if (room is not CombatRoom { Encounter: ActFourBossEncounter boss })
        {
            return true;
        }

        __result =
        [
            new GoldReward(boss.MinGoldReward, boss.MaxGoldReward, player),
            new CardReward(CardCreationOptions.ForRoom(player, RoomType.Boss).WithFlags(CardCreationFlags.IsFromCombat), GohanBalance.ActFourBossCardChoices, player),
        ];
        return false;
    }
}

[HarmonyPatch(typeof(RewardsSet), "TryGenerateTutorialRewards")]
internal static class GohanActFourTutorialRewardsPatch
{
    private static bool Prefix(AbstractRoom room, ref bool __result)
    {
        if (room is not CombatRoom { Encounter: ActFourBossEncounter })
        {
            return true;
        }

        __result = false;
        return false;
    }
}

[HarmonyPatch(typeof(ActModel), nameof(ActModel.AssetPaths), MethodType.Getter)]
internal static class GohanActFourMapAssetsPatch
{
    private static void Postfix(ActModel __instance, ref IEnumerable<string> __result)
    {
        if (__instance is GohanActFour)
        {
            __result = __result.Concat(ModelDb.Encounter<BuuBossEncounter>().MapNodeAssetPaths)
                .Concat(ModelDb.Encounter<CellMaxBossEncounter>().MapNodeAssetPaths);
        }
    }
}

#if STS2_BETA
[HarmonyPatch(typeof(NMapScreen), nameof(NMapScreen.SetMap))]
internal static class GohanActFourMapIconPatch
{
    private static readonly MethodInfo NormalCreate = AccessTools.Method(
        typeof(NNormalMapPoint),
        nameof(NNormalMapPoint.Create),
        [typeof(MapPoint), typeof(NMapScreen), typeof(IRunState)]);

    private static readonly MethodInfo RedirectCreate = AccessTools.Method(
        typeof(GohanActFourMapIconPatch),
        nameof(CreateMapPoint));

    private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        foreach (var instruction in instructions)
        {
            if (instruction.Calls(NormalCreate))
            {
                instruction.opcode = OpCodes.Call;
                instruction.operand = RedirectCreate;
            }

            yield return instruction;
        }
    }

    private static NMapPoint CreateMapPoint(MapPoint point, NMapScreen screen, IRunState runState) =>
        GohanActFour.GetIntermediateBoss(runState.Act, point) is { } boss
            ? NBossMapPoint.Create(point, screen, boss, runState)
            : NNormalMapPoint.Create(point, screen, runState);
}
#else
// 正式版 NBossMapPoint.Create 无 encounter 参数且在 _Ready 里固定读 Act.BossEncounter，
// 先拦截 _Ready 换图，再在 SetMap 后把两个中间 Boss 节点替换成 NBossMapPoint。
[HarmonyPatch(typeof(NBossMapPoint), nameof(NBossMapPoint._Ready))]
internal static class GohanActFourBossPointReadyPatch
{
    private static void Postfix(
        NBossMapPoint __instance,
        IRunState ____runState,
        ref bool ____usesSpine,
        Node2D ____spineSprite,
        ref TextureRect? ____placeholderImage,
        ref TextureRect? ____placeholderOutline)
    {
        if (GohanActFour.GetIntermediateBoss(____runState.Act, __instance.Point) is not { } boss)
        {
            return;
        }

        ____usesSpine = false;
        ____spineSprite.Visible = false;
        ____placeholderImage ??= __instance.GetNode<TextureRect>("%PlaceholderImage");
        ____placeholderOutline ??= __instance.GetNode<TextureRect>("%PlaceholderOutline");
        ____placeholderImage.Visible = true;
        ____placeholderImage.Texture = PreloadManager.Cache.GetAsset<Texture2D>(boss.BossNodePath + ".png");
        ____placeholderOutline.Texture = PreloadManager.Cache.GetAsset<Texture2D>(boss.BossNodePath + "_outline.png");
        __instance.RefreshVisualsInstantly();
    }
}

[HarmonyPatch(typeof(NMapScreen), nameof(NMapScreen.SetMap))]
internal static class GohanActFourMapIconPatch
{
    private static void Postfix(
        NMapScreen __instance,
        ActMap map,
        RunState ____runState,
        Control ____points,
        Dictionary<MapCoord, NMapPoint> ____mapPointDictionary)
    {
        if (____runState.Act is not GohanActFour)
        {
            return;
        }

        foreach (var point in map.GetAllMapPoints())
        {
            if (GohanActFour.GetIntermediateBoss(____runState.Act, point) == null
                || !____mapPointDictionary.TryGetValue(point.coord, out var oldNode))
            {
                continue;
            }

            var bossNode = NBossMapPoint.Create(point, __instance, ____runState);
            ____points.AddChildSafely(bossNode);
            // 正式版画路线时，普通节点取 Position，Boss 节点取矩形中心。
            bossNode.Position = oldNode.Position - bossNode.Size * 0.5f;
            ____mapPointDictionary[point.coord] = bossNode;

            var selfPath = bossNode.GetPath();
            bossNode.FocusNeighborLeft = selfPath;
            bossNode.FocusNeighborRight = selfPath;
            bossNode.FocusNeighborTop = selfPath;
            bossNode.FocusNeighborBottom = selfPath;
            bossNode.State = oldNode.State;
            bossNode.RefreshVisualsInstantly();
            bossNode.VoteContainer.RefreshPlayerVotes();

            ____points.RemoveChild(oldNode);
            oldNode.QueueFreeSafely();
        }
    }
}
#endif
