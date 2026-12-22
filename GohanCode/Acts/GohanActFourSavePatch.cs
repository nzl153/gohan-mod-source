using HarmonyLib;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Saves.Runs;

namespace GohanMod.GohanCode.Acts;

/// <summary>
/// 第四幕没有事件、普通战和精英，存档时空列表不写出，读回来是 null，原版直接 Select 会崩（继续游戏、快速 SL 都走这里）。
/// </summary>
[HarmonyPatch(typeof(RoomSet), nameof(RoomSet.FromSave))]
internal static class GohanActFourSavePatch
{
    [HarmonyPrefix]
    private static void FillEmptyLists(SerializableRoomSet save)
    {
        save.EventIds ??= [];
        save.NormalEncounterIds ??= [];
        save.EliteEncounterIds ??= [];
    }
}
