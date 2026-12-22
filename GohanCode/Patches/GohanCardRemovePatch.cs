using Godot;
using HarmonyLib;
using GohanMod.GohanCode.Fx;
using GohanMod.GohanCode.Presentation;
using GohanCharacter = GohanMod.GohanCode.Character.Gohan;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Vfx.Cards;

namespace GohanMod.GohanCode.Patches;

// 删牌：原版特效照跑（计时和自行释放都不动），只是藏起来，换成电弧后碎裂。
[HarmonyPatch(typeof(NCardRemoveVfx), nameof(NCardRemoveVfx._Ready))]
public static class GohanCardRemovePatch
{
    private static readonly AccessTools.FieldRef<NCardRemoveVfx, NCard> CardNode =
        AccessTools.FieldRefAccess<NCardRemoveVfx, NCard>("_cardNode");

    public static void Postfix(NCardRemoveVfx __instance)
    {
        var card = CardNode(__instance);
        if (card?.Model?.Owner?.Character is not GohanCharacter)
        {
            return;
        }

        __instance.Visible = false;
        GohanCardRemoveFx.Play(__instance.GetParent(), card, card.GlobalPosition, card.Rotation, card.GetCurrentSize());
        GohanSfx.Play(__instance.GetTree().Root, "remove_shatter", -8f);
    }
}
