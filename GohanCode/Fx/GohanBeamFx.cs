using Godot;

namespace GohanMod.GohanCode.Fx;

internal static class GohanBeamFx
{
    internal readonly record struct Style(Color Beam, Color Core, float CanvasHeight,
        float Grow, float Hold, float Fade, float OrbScale, bool Coil = false, Color? CoilColor = null, Color? CoilEdge = null)
    {
        public float Duration => Grow + Hold + Fade;
    }

    private const string ShaderPath = "res://Gohan/Shaders/gohan_kamehameha_beam.gdshader";
    private const string FallbackPath = "res://Gohan/Images/Vfx/gohan_kamehameha_beam.png";
    private const float Headroom = 1.10f;
    private const float NeckWidth = 0.46f;
    private const float Thickness = 0.52f;
    private const float CannonNeckWidth = 0.84f;
    private const float CannonThickness = 0.19f;
    private const float OrbStretch = 1.55f;
    private const float OrbPush = 0.22f;
    private static Shader _shader;
    private static Texture2D _canvas;
    private static NoiseTexture2D _noise;
    private static readonly Dictionary<(Color Beam, Color Core), (Texture2D Halo, Texture2D Rim, Texture2D Core)> OrbTextures = new();

    internal static void Play(Node2D anchor, Vector2 start, Vector2 end, Style style, Action<bool> feedback)
    {
        var direction = end - start;
        var distance = direction.Length();
        // 不设 TopLevel，保留战斗房间的震屏位移；只把世界缩放归回 1。
        var holder = new Node2D { Name = "GohanEnergyBeamFx", ZIndex = 24 };
        anchor.AddChild(holder);
        holder.GlobalPosition = start;
        holder.GlobalScale = Vector2.One;
        holder.GlobalRotation = direction.Angle();
        GohanFxKit.FreeLater(holder, style.Duration + 0.55f);

        if (_shader == null && ResourceLoader.Exists(ShaderPath))
        {
            _shader = ResourceLoader.Load<Shader>(ShaderPath);
        }

        var tween = holder.CreateTween();
        if (_shader != null)
        {
            var material = CreateMaterial(style);
            var beam = CreateBeamSprite(_canvas ??= CreateCanvas(), material, distance * Headroom, style.CanvasHeight);
            holder.AddChild(beam);
            tween.TweenProperty(material, "shader_parameter/progress", 1f / Headroom, style.Grow)
                .SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
            tween.TweenCallback(Callable.From(() => feedback(false)));
            tween.TweenInterval(style.Hold);
            tween.TweenCallback(Callable.From(() => FinishBeam(holder, distance, style, feedback)));
            tween.TweenProperty(material, "shader_parameter/intensity", 0f, style.Fade);
        }
        else
        {
            GD.PrintErr($"[Gohan][Vfx] Beam shader failed to load: {ShaderPath}");
            var texture = ResourceLoader.Exists(FallbackPath) ? ResourceLoader.Load<Texture2D>(FallbackPath) : null;
            if (texture == null)
            {
                GD.PrintErr($"[Gohan][Vfx] Beam texture failed to load: {FallbackPath}");
                return;
            }

            var beam = CreateBeamSprite(texture, GohanFxKit.Additive(), distance, style.CanvasHeight * 0.38f);
            beam.Modulate = style.Core.Lerp(style.Beam, 0.38f);
            var fullScale = beam.Scale.X;
            beam.Scale = new Vector2(fullScale * 0.02f, beam.Scale.Y);
            holder.AddChild(beam);
            tween.TweenProperty(beam, "scale:x", fullScale, style.Grow)
                .SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
            tween.TweenCallback(Callable.From(() => feedback(false)));
            tween.TweenInterval(style.Hold);
            tween.TweenCallback(Callable.From(() => FinishBeam(holder, distance, style, feedback)));
            tween.TweenProperty(beam, "modulate:a", 0f, style.Fade);
        }

        SpawnMuzzleOrb(holder, style);
    }

    private static ShaderMaterial CreateMaterial(Style style)
    {
        _noise ??= new NoiseTexture2D
        {
            Width = 256,
            Height = 256,
            Seamless = true,
            Noise = new FastNoiseLite
            {
                NoiseType = FastNoiseLite.NoiseTypeEnum.SimplexSmooth,
                Frequency = 0.014f,
                FractalOctaves = 3,
            },
        };

        var material = new ShaderMaterial { Shader = _shader };
        material.SetShaderParameter("noise_tex", _noise);
        material.SetShaderParameter("beam_color", style.Beam);
        material.SetShaderParameter("core_color", style.Core);
        material.SetShaderParameter("progress", 0f);
        material.SetShaderParameter("intensity", 1f);
        if (style.Coil)
        {
            material.SetShaderParameter("coil_strength", 1f);
            material.SetShaderParameter("coil_width", 0.034f);
            material.SetShaderParameter("neck_width", CannonNeckWidth);
            material.SetShaderParameter("thickness", CannonThickness);
            material.SetShaderParameter("bulge_amount", 0.04f);
            material.SetShaderParameter("noise_amount", 0.035f);
            if (style.CoilColor is { } coil)
            {
                material.SetShaderParameter("coil_color", coil);
            }

            if (style.CoilEdge is { } edge)
            {
                material.SetShaderParameter("coil_edge_color", edge);
            }
        }
        return material;
    }

    private static ImageTexture CreateCanvas()
    {
        // Sprite2D 只用这张纹理提供 UV，画面由 shader 生成。
        var image = Image.CreateEmpty(4, 4, false, Image.Format.Rgba8);
        image.Fill(Colors.White);
        return ImageTexture.CreateFromImage(image);
    }

    private static Sprite2D CreateBeamSprite(Texture2D texture, Material material, float width, float height) => new()
    {
        Texture = texture,
        Offset = new Vector2(texture.GetWidth() * 0.5f, 0f),
        Scale = new Vector2(width / texture.GetWidth(), height / texture.GetHeight()),
        Material = material,
    };

    // 辉光、彩色边缘、白芯各有独立的尺寸和起亮时间。
    private static void SpawnMuzzleOrb(Node2D holder, Style style)
    {
        var root = style.Coil ? CannonNeckWidth * CannonThickness : NeckWidth * Thickness;
        var diameter = style.CanvasHeight * root * style.OrbScale;
        var push = diameter * OrbPush;
        var orb = GetOrCreateOrbTextures(style.Beam, style.Core);
        var halo = SpawnOrbLayer(orb.Halo, 0.20f, -1);
        var rim = SpawnOrbLayer(orb.Rim, 0.15f, 0);
        var core = SpawnOrbLayer(orb.Core, 0.10f, 1);
        var rimScale = new Vector2(diameter * OrbStretch, diameter) / 144f;
        var tween = holder.CreateTween().SetParallel();
        Grow(halo, new Vector2(1.30f * OrbStretch, 1.18f) * diameter / 160f, 0.85f, 0.45f, 0.70f);
        Grow(rim, rimScale, 1f, 0.40f, 0.65f);
        Grow(core, new Vector2(OrbStretch, 1f) * (diameter * 0.58f / 128f), 0.95f, 0.35f, 0.60f);
        // 最长一段放大在 0.70*Grow 结束，补足剩余 0.30*Grow 后再进入 Hold 呼吸，淡出才能与光束对齐。
        tween.Chain().TweenInterval(style.Grow * 0.30f);
        tween.Chain().TweenProperty(rim, "scale", rimScale * 0.90f, style.Hold * 0.5f)
            .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        tween.Chain().TweenProperty(rim, "scale", rimScale * 1.02f, style.Hold * 0.5f)
            .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        tween.Chain().TweenProperty(halo, "modulate:a", 0f, style.Fade)
            .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.In);
        tween.Parallel().TweenProperty(rim, "modulate:a", 0f, style.Fade)
            .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.In);
        tween.Parallel().TweenProperty(core, "modulate:a", 0f, style.Fade * 0.8f)
            .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.In);

        Sprite2D SpawnOrbLayer(Texture2D texture, float scale, int zIndex)
        {
            var layer = new Sprite2D
            {
                Texture = texture,
                Material = GohanFxKit.Additive(),
                Modulate = Colors.White with { A = 0f },
                Scale = Vector2.One * scale,
                Position = new Vector2(push, 0f),
                ZIndex = zIndex,
            };
            holder.AddChild(layer);
            return layer;
        }

        void Grow(Sprite2D sprite, Vector2 peak, float opacity, float fadeIn, float expand)
        {
            tween.TweenProperty(sprite, "modulate:a", opacity, style.Grow * fadeIn)
                .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
            tween.TweenProperty(sprite, "scale", peak, style.Grow * expand)
                .SetTrans(Tween.TransitionType.Expo).SetEase(Tween.EaseType.Out);
        }
    }

    private static (Texture2D Halo, Texture2D Rim, Texture2D Core) GetOrCreateOrbTextures(Color beam, Color core)
    {
        if (OrbTextures.TryGetValue((beam, core), out var cached))
        {
            return cached;
        }

        var faded = beam with { A = 0f };
        cached = (
            CreateSoftGlow(160, beam, faded, 0f, 1.55f),
            CreateSoftGlow(144, beam, faded, 0.30f, 1.32f),
            CreateSoftGlow(128, Colors.White, core, 0.45f, 1.86f));
        OrbTextures[(beam, core)] = cached;
        return cached;
    }

    private static ImageTexture CreateSoftGlow(int size, Color inner, Color outer, float core, float falloff)
    {
        var image = Image.CreateEmpty(size, size, false, Image.Format.Rgba8);
        var half = size * 0.5f;
        for (var y = 0; y < size; y++)
        {
            for (var x = 0; x < size; x++)
            {
                var p = new Vector2(x + 0.5f - half, y + 0.5f - half) / half;
                var d = p.Length();
                if (d < 1f)
                {
                    var color = inner.Lerp(outer, Mathf.Pow(d, 0.85f));
                    var k = core * Mathf.Exp(-d * d / (0.17f * 0.17f));
                    color.A = Mathf.Min(1f, Mathf.Pow(1f - d, falloff) + k);
                    image.SetPixel(x, y, color);
                }
            }
        }
        return ImageTexture.CreateFromImage(image);
    }

    private static void FinishBeam(Node2D holder, float distance, Style style, Action<bool> feedback)
    {
        try
        {
            var burst = new Node2D { Name = "GohanBeamEndBurst", Position = new Vector2(distance, 0f), ZIndex = 8 };
            holder.AddChild(burst);
            var radius = style.CanvasHeight * 0.16f;
            var flash = new Sprite2D
            {
                Texture = GohanFxKit.SoftDot,
                Material = GohanFxKit.Additive(),
                Modulate = style.Core,
                Scale = Vector2.One * (radius / 96f),
            };
            burst.AddChild(flash);
            var tween = burst.CreateTween().SetParallel();
            tween.TweenProperty(flash, "scale", flash.Scale * 1.9f, 0.19f);
            tween.TweenProperty(flash, "modulate:a", 0f, 0.24f);
            SpawnRing(burst, style.Beam, radius * 0.23f, radius, 0.34f);
            SpawnRing(burst, style.Core, radius * 0.17f, radius * 0.68f, 0.26f, 0.06f);
            feedback(true);
        }
        catch (Exception ex)
        {
            GD.PrintErr($"[Gohan][Vfx] Beam end burst failed: {ex}");
        }
    }

    internal static void SpawnRing(Node2D layer, Color color, float startRadius, float endRadius, float duration, float delay = 0f)
    {
        const float textureRingRadius = 57.6f;
        var ring = new Sprite2D
        {
            Texture = GohanFxKit.Ring,
            Material = GohanFxKit.Additive(),
            Modulate = color with { A = 0f },
            Scale = Vector2.One * (startRadius / textureRingRadius),
        };
        layer.AddChild(ring);
        var scaleTween = ring.CreateTween();
        scaleTween.TweenProperty(ring, "scale", Vector2.One * (endRadius / textureRingRadius), duration)
            .SetDelay(delay).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
        var alphaTween = ring.CreateTween();
        if (delay > 0f)
        {
            alphaTween.TweenInterval(delay);
        }

        alphaTween.TweenProperty(ring, "modulate:a", color.A, 0.025f);
        alphaTween.TweenProperty(ring, "modulate:a", 0f, MathF.Max(duration - 0.025f, 0.01f));
    }
}
