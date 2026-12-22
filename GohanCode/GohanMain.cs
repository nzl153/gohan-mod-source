using BaseLib.Config;
using GohanMod.GohanCode.Config;
using HarmonyLib;
using MegaCrit.Sts2.Core.Modding;

namespace GohanMod.GohanCode;

[ModInitializer(nameof(Initialize))]
public static class GohanMain
{
    public const string ModId = "Gohan";

    public static void Initialize()
    {
        var harmony = new Harmony(ModId);
        harmony.PatchAll();

        var config = new GohanModConfig();
        config.Load();
        ModConfigRegistry.Register(ModId, config);
    }
}
