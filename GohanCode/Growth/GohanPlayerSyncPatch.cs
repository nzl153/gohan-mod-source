using BaseLib.Patches.Saves;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Saves.Runs;

namespace GohanMod.GohanCode.Growth;

/// <summary>
/// 补齐 BaseLib 在联机重连 / 中途状态同步时未钩住 <see cref="Player.SyncWithSerializedPlayer"/> 的缺口，
/// 确保挂在 Player 上的 <see cref="GohanGrowth"/> SavedSpireField 在同步后与服务端一致。
/// </summary>
[HarmonyPatch(typeof(Player), nameof(Player.SyncWithSerializedPlayer))]
internal static class GohanPlayerSyncPatch
{
    [HarmonyPostfix]
    private static void Postfix(Player __instance, SerializablePlayer player)
    {
        ExtendedSaveHandlers<Player, SerializablePlayer>.Load(player, __instance);
    }
}
