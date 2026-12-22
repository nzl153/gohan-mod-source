using Godot;

namespace GohanMod.GohanCode.Fx;

/// <summary>「最后的希望」阶段罩在悟饭身上的细雨，挂在立绘父节点下，离开该阶段就撤掉。</summary>
public static class GohanRainFx
{
    private const string NodeName = "GohanRain";

    public static void Set(Sprite2D model, bool on)
    {
        var parent = model.GetParent();
        if (parent == null)
        {
            return;
        }

        var existing = parent.GetNodeOrNull<CpuParticles2D>(NodeName);
        if (!on)
        {
            existing?.QueueFree();
            return;
        }

        if (existing != null)
        {
            return;
        }

        var streak = new GradientTexture2D
        {
            Width = 2,
            Height = 40,
            FillFrom = new Vector2(0.5f, 0f),
            FillTo = new Vector2(0.5f, 1f),
            Gradient = new Gradient { Colors = [new Color(0.8f, 0.86f, 1f, 0f), new Color(0.85f, 0.9f, 1f, 0.55f)] },
        };
        var rain = new CpuParticles2D
        {
            Name = NodeName,
            Texture = streak,
            Amount = 90,
            Lifetime = 0.55,
            Preprocess = 0.6,
            Position = new Vector2(0f, -560f),
            EmissionShape = CpuParticles2D.EmissionShapeEnum.Rectangle,
            EmissionRectExtents = new Vector2(260f, 10f),
            Direction = new Vector2(-0.18f, 1f),
            Spread = 2f,
            Gravity = Vector2.Zero,
            InitialVelocityMin = 1300f,
            InitialVelocityMax = 1600f,
            ParticleFlagAlignY = true,
            ScaleAmountMin = 0.7f,
            ScaleAmountMax = 1.2f,
            ZIndex = 2,
        };
        parent.AddChild(rain);
    }
}
