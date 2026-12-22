using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace GohanMod.GohanCode.Patches;

/// <summary>悟饭的能量球在获得能量时弹一下、亮一下（原版只放一圈很淡的粒子）。</summary>
[HarmonyPatch(typeof(NEnergyCounter), "OnEnergyChanged")]
public static class GohanEnergyCounterPulsePatch
{
    [HarmonyPostfix]
    public static void Postfix(NEnergyCounter __instance, int oldEnergy, int newEnergy)
    {
        if (newEnergy <= oldEnergy || __instance.SceneFilePath != GohanAssets.EnergyCounterScene)
        {
            return;
        }

        // 原版播 %EnergyVfxBack/Front 粒子容器，场景里是老的 CPUParticles2D，两个版本都自己播。
        __instance.GetNodeOrNull<CpuParticles2D>("BurstBack")?.Restart();
        __instance.GetNodeOrNull<CpuParticles2D>("BurstFront")?.Restart();
        var layers = __instance.GetNodeOrNull<Control>("%Layers");
        if (layers == null)
        {
            return;
        }

        layers.PivotOffset = layers.Size / 2f;
        var tween = layers.CreateTween();
        tween.TweenProperty(layers, "scale", new Vector2(1.18f, 1.18f), 0.08f)
            .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        tween.Parallel().TweenProperty(layers, "modulate", new Color(1.7f, 1.6f, 2f), 0.08f);
        tween.TweenProperty(layers, "scale", Vector2.One, 0.32f)
            .SetTrans(Tween.TransitionType.Elastic).SetEase(Tween.EaseType.Out);
        tween.Parallel().TweenProperty(layers, "modulate", Colors.White, 0.3f);
    }
}
