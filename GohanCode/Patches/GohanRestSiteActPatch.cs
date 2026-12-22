using System.Reflection.Emit;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.RestSite;
using MegaCrit.Sts2.Core.Runs;

namespace GohanMod.GohanCode.Patches;

[HarmonyPatch(typeof(NRestSiteCharacter), nameof(NRestSiteCharacter._Ready))]
internal static class GohanRestSiteActPatch
{
    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> ClampAnimationAct(IEnumerable<CodeInstruction> instructions)
    {
        var actIndexGetter = AccessTools.PropertyGetter(typeof(IRunState), nameof(IRunState.CurrentActIndex));
        var clamp = AccessTools.Method(typeof(GohanRestSiteActPatch), nameof(ClampActIndex));
        if (actIndexGetter == null)
        {
            return instructions;
        }
        var matcher = new CodeMatcher(instructions)
            .MatchStartForward(new CodeMatch(instruction => instruction.Calls(actIndexGetter)));
        // 游戏改了这段就不插，最坏只是第四幕休息动画报错，不能拖垮整个 mod 的补丁。
        return matcher.IsValid
            ? matcher.Advance(1).Insert(new CodeInstruction(OpCodes.Call, clamp)).InstructionEnumeration()
            : matcher.Start().InstructionEnumeration();
    }

    // 只管自己的第四幕，别的 mod 加的幕交给它们自己处理
    private static int ClampActIndex(int actIndex) =>
        RunManager.Instance.DebugOnlyGetState()?.Act is Acts.GohanActFour ? Math.Min(actIndex, 2) : actIndex;
}
