using System.Reflection;
using BaseLib.Config;
using BaseLib.Config.UI;
using HarmonyLib;

namespace GohanMod.GohanCode.Config;

// 设置页标题后面标上版本号，方便玩家反馈。
[HarmonyPatch]
public static class GohanConfigTitleVersionPatch
{
    private static MethodBase Target => AccessTools.Method(typeof(NModConfigSubmenu), "GetModTitle");

    private static bool Prepare() => Target != null;

    private static MethodBase TargetMethod() => Target;

    private static void Postfix(ModConfig config, ref string __result)
    {
        if (config is not GohanModConfig)
        {
            return;
        }

        var version = typeof(GohanModConfig).Assembly.GetName().Version!.ToString(3);
#if STS2_BETA
        __result += $"  v{version} (Beta)";
#else
        __result += $"  v{version}";
#endif
    }
}
