using Godot;

namespace GohanMod.GohanCode.Presentation;

/// <summary>招式音效。文件在 Gohan/Audio/sfx/gh_*.ogg，响度统一 -16 LUFS，默认压到 -6 dB，有点感觉就行。</summary>
public static class GohanSfx
{
    public static void Play(Node parent, string name, float volumeDb = -6f, float delay = 0f)
    {
        if (!GodotObject.IsInstanceValid(parent) || !parent.IsInsideTree())
        {
            return;
        }

        if (delay > 0f)
        {
            parent.GetTree().CreateTimer(delay).Timeout += () => Play(parent, name, volumeDb);
            return;
        }

        var path = $"res://Gohan/Audio/sfx/gh_{name}.ogg";
        if (!ResourceLoader.Exists(path))
        {
            return;
        }

        var player = new AudioStreamPlayer
        {
            Stream = ResourceLoader.Load<AudioStream>(path),
            VolumeDb = volumeDb,
            PitchScale = (float)GD.RandRange(0.97, 1.03),
        };
        parent.AddChild(player);
        player.Finished += player.QueueFree;
        player.Play();
    }
}
