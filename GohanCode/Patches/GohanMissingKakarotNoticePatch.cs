#nullable enable
using BaseLib.Config;
using Godot;
using GohanMod.GohanCode.Acts;
using GohanMod.GohanCode.Config;
using GohanMod.GohanCode.Presentation;
using HarmonyLib;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.Screens.MainMenu;

namespace GohanMod.GohanCode.Patches;

[HarmonyPatch(typeof(NMainMenu), nameof(NMainMenu._Ready))]
internal static class GohanMissingKakarotNoticePatch
{
    private static bool _shown;

    [HarmonyPostfix]
    private static void ShowOnce(NMainMenu __instance)
    {
        if (!_shown && !GohanModConfig.HideMissingKakarotNotice && GohanActFour.FriezaEncounter == null)
        {
            Callable.From(() =>
            {
                TaskHelper.RunSafely(ShowWhenReady(__instance));
            }).CallDeferred();
        }
    }

    private static async Task ShowWhenReady(NMainMenu menu)
    {
        while (GodotObject.IsInstanceValid(menu) && menu.IsInsideTree() && NModalContainer.Instance?.OpenModal != null)
        {
            await menu.ToSignal(menu.GetTree(), SceneTree.SignalName.ProcessFrame);
        }

        if (_shown || !GodotObject.IsInstanceValid(menu) || !menu.IsInsideTree())
        {
            return;
        }

        _shown = true;
        GohanNoticePanel.Show(menu, Text("title"), Text("body"), Text("close"), Text("hide"), LocManager.Instance?.Language ?? "eng", static () =>
        {
            GohanModConfig.HideMissingKakarotNotice = true;
            ModConfigRegistry.Get<GohanModConfig>()?.Save();
        });
    }

    private static string Text(string key) =>
        new LocString("settings_ui", $"GOHANMOD-MISSING_KAKAROT_NOTICE.{key}").GetRawText();
}
