using System.Reflection;
using HarmonyLib;

namespace GohanMod.GohanCode.Config;

/// <summary>
/// 反射读卡卡罗特 mod 的联动设置，不引用它的程序集。
/// 没装卡卡罗特、或装的是还没有这个设置的老版本时返回 null，由调用方决定怎么处理。
/// </summary>
public static class KakarotSettings
{
    private const string ConfigTypeName = "KakarotMod.KakarotCode.Config.KakarotModConfig";

    public static bool? Get(string name) =>
        AccessTools.TypeByName(ConfigTypeName)
            ?.GetProperty(name, BindingFlags.Public | BindingFlags.Static)
            ?.GetValue(null) as bool?;
}
