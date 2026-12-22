using Godot;
using GohanMod.GohanCode.Fx;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Vfx;

namespace GohanMod.GohanCode.Patches;

// 悟饭的卡牌拖尾场景只是个空壳，这里按场景路径认出来再挂上筋斗云。
[HarmonyPatch(typeof(NCardTrailVfx), nameof(NCardTrailVfx._Ready))]
public static class GohanCardTrailPatch
{
    private const string SilhouettePath = "res://images/packed/vfx/small_card_silhouette.png";

    public static void Postfix(NCardTrailVfx __instance)
    {
        // 卡卡罗特实测过两种情况都会出现，名字和场景路径都认。
        if (__instance.Name != "CardTrailGohan" && __instance.SceneFilePath != GohanAssets.CardTrailScene)
        {
            return;
        }

        var sprites = __instance.GetNode<Node2D>("Sprites");
        var silhouette = ResourceLoader.Load<Texture2D>(SilhouettePath);
        var additive = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add };
        sprites.AddChild(new Sprite2D { Texture = silhouette, Modulate = new Color(1f, 0.78f, 0.2f, 0.7f), Scale = new Vector2(1.1f, 1.054f), Material = additive });
        sprites.AddChild(new Sprite2D { Texture = silhouette, Modulate = new Color(1f, 0.95f, 0.6f, 0.45f), Scale = new Vector2(0.9f, 0.9f), Material = additive });

        GohanNimbusTrail.Attach(__instance, 0.75f);
    }
}
