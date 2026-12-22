using Godot;
using GohanMod.GohanCode.Character;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Nodes.Screens.CharacterSelect;

namespace GohanMod.GohanCode.Patches;

/// <summary>选人界面的两个声音：选中悟饭时播一句语音（不叠音），开局过场换成和卡卡罗特一样的擦除音。</summary>
[HarmonyPatch]
public static class GohanSelectVoicePatch
{
    private const string WipeEvent = "event:/sfx/ui/wipe_gohan";
    private static AudioStreamPlayer _voice;

    [HarmonyPatch(typeof(NCharacterSelectButton), nameof(NCharacterSelectButton.Select))]
    [HarmonyPostfix]
    public static void SelectPostfix(NCharacterSelectButton __instance)
    {
        if (__instance?.Character is not Gohan || (GodotObject.IsInstanceValid(_voice) && _voice.Playing))
        {
            return;
        }

        _voice = Play("res://Gohan/Audio/voice/select_voice.ogg");
    }

    // mod 加不了 FMOD 事件，命中我们的假事件名就自己播，并拦下原生调用。
    [HarmonyPatch(typeof(SfxCmd), nameof(SfxCmd.Play), new[] { typeof(string), typeof(float) })]
    [HarmonyPrefix]
    public static bool WipePrefix(string sfx)
    {
        if (sfx != WipeEvent)
        {
            return true;
        }

        Play("res://Gohan/Audio/ui/transition.ogg");
        return false;
    }

    private static AudioStreamPlayer Play(string path)
    {
        if (Engine.GetMainLoop() is not SceneTree tree || ResourceLoader.Load<AudioStream>(path) is not { } stream)
        {
            return null;
        }

        var player = new AudioStreamPlayer { Stream = stream };
        tree.Root.AddChild(player);
        player.Finished += player.QueueFree;
        player.Play();
        return player;
    }
}
