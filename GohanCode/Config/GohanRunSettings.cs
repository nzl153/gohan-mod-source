using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Multiplayer.Game.Lobby;
using MegaCrit.Sts2.Core.Multiplayer.Serialization;
using MegaCrit.Sts2.Core.Multiplayer.Transport;
using MegaCrit.Sts2.Core.Runs;

namespace GohanMod.GohanCode.Config;

/// <summary>
/// 开局生成地图时用到的设置（第四幕连战、龙珠精英，含卡卡罗特那边的两个联动开关）。
/// 单人读本地设置。联机各端各自生成地图，统一用房主的：房主点开始前把这份快照发给所有人，
/// 和原版的开始消息走同一条可靠通道，所以一定先到。读档不会重新生成地图，不用存档。
/// 没收到（房主装的是还不发这份快照的旧版）就按默认值，和以前联机的行为一样。
/// </summary>
public sealed record GohanRunSettings(
    bool DisableBossRush,
    bool AllowBossRushForAll,
    bool? KakarotLinkBossRush,
    bool DisableAllElites,
    bool DisableSaibamen,
    bool DisableCellJr,
    bool DisableDabura,
    bool AllowSaibamenForAll,
    bool? KakarotLinkElites)
{
    private static GohanRunSettings _fromHost;

    public static GohanRunSettings For(RunManager runManager) =>
        runManager.IsSingleplayerOrFakeMultiplayer ? Local() : _fromHost ?? Defaults();

    private static GohanRunSettings Local() => new(
        GohanModConfig.DisableBossRush,
        GohanModConfig.AllowBossRushForAll,
        KakarotSettings.Get("LinkGohanBossRush"),
        GohanModConfig.DisableDragonBallElites,
        GohanModConfig.DisableSaibamenElite,
        GohanModConfig.DisableCellJrElite,
        GohanModConfig.DisableDaburaElite,
        GohanModConfig.AllowSaibamenForAll,
        KakarotSettings.Get("LinkGohanElites"));

    // 卡卡罗特的开关保留 null（老版本），由调用方按兼容规则处理。
    private static GohanRunSettings Defaults() => new(
        false, false, KakarotSettings.Get("LinkGohanBossRush") is null ? null : true,
        false, false, false, false, false, null);

    internal static void LobbyOpened(INetGameService netService)
    {
        _fromHost = null;
        netService.RegisterMessageHandler<GohanRunSettingsMessage>(Received);
    }

    internal static void LobbyClosed(INetGameService netService) =>
        netService.UnregisterMessageHandler<GohanRunSettingsMessage>(Received);

    internal static void BeforeHostBeginsRun(INetGameService netService)
    {
        if (netService.Type != NetGameType.Host)
        {
            return;
        }

        _fromHost = Local();
        netService.SendMessage(new GohanRunSettingsMessage { Settings = _fromHost });
    }

    private static void Received(GohanRunSettingsMessage message, ulong senderId) => _fromHost = message.Settings;
}

public struct GohanRunSettingsMessage : INetMessage
{
    public GohanRunSettings Settings;

    public bool ShouldBroadcast => true;
    public NetTransferMode Mode => NetTransferMode.Reliable;
    public LogLevel LogLevel => LogLevel.Debug;
    public bool ShouldBuffer => true;

    public void Serialize(PacketWriter writer)
    {
        writer.WriteBool(Settings.DisableBossRush);
        writer.WriteBool(Settings.AllowBossRushForAll);
        WriteNullable(writer, Settings.KakarotLinkBossRush);
        writer.WriteBool(Settings.DisableAllElites);
        writer.WriteBool(Settings.DisableSaibamen);
        writer.WriteBool(Settings.DisableCellJr);
        writer.WriteBool(Settings.DisableDabura);
        writer.WriteBool(Settings.AllowSaibamenForAll);
        WriteNullable(writer, Settings.KakarotLinkElites);
    }

    public void Deserialize(PacketReader reader)
    {
        Settings = new GohanRunSettings(
            reader.ReadBool(),
            reader.ReadBool(),
            ReadNullable(reader),
            reader.ReadBool(),
            reader.ReadBool(),
            reader.ReadBool(),
            reader.ReadBool(),
            reader.ReadBool(),
            ReadNullable(reader));
    }

    private static void WriteNullable(PacketWriter writer, bool? value)
    {
        writer.WriteBool(value.HasValue);
        writer.WriteBool(value ?? false);
    }

    private static bool? ReadNullable(PacketReader reader)
    {
        var hasValue = reader.ReadBool();
        var value = reader.ReadBool();
        return hasValue ? value : null;
    }
}

// 两个分支的构造函数参数不同，带每日时间的那个会转调参数最少的这个。
[HarmonyPatch]
internal static class GohanRunSettingsLobbyOpenPatch
{
    private static MethodBase TargetMethod() =>
        AccessTools.GetDeclaredConstructors(typeof(StartRunLobby)).OrderBy(c => c.GetParameters().Length).First();

    private static void Postfix(StartRunLobby __instance) => GohanRunSettings.LobbyOpened(__instance.NetService);
}

[HarmonyPatch]
internal static class GohanRunSettingsLobbyPatches
{
    [HarmonyPatch(typeof(StartRunLobby), nameof(StartRunLobby.CleanUp))]
    [HarmonyPrefix]
    private static void Closed(StartRunLobby __instance) => GohanRunSettings.LobbyClosed(__instance.NetService);

    [HarmonyPatch(typeof(StartRunLobby), "BeginRunForAllPlayers")]
    [HarmonyPrefix]
    private static void BeforeBegin(StartRunLobby __instance) => GohanRunSettings.BeforeHostBeginsRun(__instance.NetService);
}
