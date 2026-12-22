using Godot;

namespace GohanMod.GohanCode.Presentation;

/// <summary>
/// 潜力封印：能量球上方一颗暗紫宝石，潜力越多裂痕越多、缝里透出的黑紫火越旺；
/// 到觉醒门槛时封印碎裂一下，攒满爆发值时整颗宝石跳动。
/// </summary>
public sealed partial class GohanPotentialSeal : Control
{
    private const float Side = 190f;

    private const string ShaderCode = """
        shader_type canvas_item;
        uniform float progress = 0.0;
        uniform float awake = 0.0;
        uniform float flame = 0.0;
        uniform float flash = 0.0;
        uniform float burst = 0.0;
        uniform float future = 0.0;

        float hash1(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }
        vec2 hash2(vec2 p) { return fract(sin(vec2(dot(p, vec2(127.1, 311.7)), dot(p, vec2(269.5, 183.3)))) * 43758.5453); }
        float noise(vec2 p) {
            vec2 i = floor(p); vec2 f = fract(p); vec2 u = f * f * (3.0 - 2.0 * f);
            return mix(mix(hash1(i), hash1(i + vec2(1.0, 0.0)), u.x), mix(hash1(i + vec2(0.0, 1.0)), hash1(i + vec2(1.0, 1.0)), u.x), u.y);
        }
        float fbm(vec2 p) { float v = 0.0; float a = 0.5; for (int i = 0; i < 4; i++) { v += a * noise(p); p *= 2.03; a *= 0.5; } return v; }
        float ndot(vec2 a, vec2 b) { return a.x * b.x - a.y * b.y; }
        float sdRhombus(vec2 p, vec2 b) {
            p = abs(p);
            float h = clamp(ndot(b - 2.0 * p, b) / dot(b, b), -1.0, 1.0);
            float d = length(p - 0.5 * b * vec2(1.0 - h, 1.0 + h));
            return d * sign(p.x * b.y + p.y * b.x - b.x * b.y);
        }
        float sdGem(vec2 p) { return max(sdRhombus(p, vec2(0.22, 0.36)), abs(p.y) - 0.29); }

        void fragment() {
            vec2 p = (UV - vec2(0.5, 0.66)) * 1.27;
            float d = sdGem(p);
            float t = TIME;

            // 黑紫火：扭曲噪声做火舌，往上拉长，外圈近黑、里圈紫、贴着宝石发亮。
            float warp = fbm(vec2(p.x * 2.0, p.y * 1.5 + t * 1.1));
            float nn = fbm(vec2(p.x * 3.6 + warp * 0.9, p.y * 2.3 + t * 1.9));
            float up = clamp(-(p.y + 0.04) * 2.4, 0.0, 1.0) * clamp(1.0 - abs(p.x) * 2.6, 0.0, 1.0);
            float reach = 0.035 + flame * (0.07 + 0.42 * up);
            float inten = clamp(1.0 - d / reach + (nn - 0.5) * (0.9 + 1.4 * up), 0.0, 1.0);
            vec3 fireCol = mix(vec3(0.05, 0.0, 0.08), vec3(0.38, 0.07, 0.64), smoothstep(0.3, 0.65, inten));
            fireCol = mix(fireCol, vec3(0.80, 0.52, 1.0), smoothstep(0.72, 0.95, inten) * (0.3 + 0.7 * awake));
            float edgeFade = smoothstep(0.0, 0.18, UV.y) * smoothstep(0.0, 0.12, UV.x) * smoothstep(1.0, 0.88, UV.x);
            float fireA = smoothstep(0.08, 0.32, inten) * clamp(flame * 3.0, 0.0, 1.0) * step(0.0, d) * edgeFade;

            // 宝石：六个切面明暗 + 中间台面。
            float ang = atan(p.y, p.x);
            float sector = floor((ang + 3.14159) / 1.0472);
            vec2 dir = vec2(cos(sector * 1.0472 - 3.14159 + 0.5236), sin(sector * 1.0472 - 3.14159 + 0.5236));
            float lit = dot(dir, normalize(vec2(-0.6, -0.8))) * 0.5 + 0.5;
            float table = step(sdGem(p * 1.9), 0.0);
            lit = mix(lit, 0.62, table);
            vec3 gem = mix(vec3(0.07, 0.02, 0.13), vec3(0.36, 0.13, 0.58), lit);
            gem += vec3(0.25, 0.15, 0.35) * smoothstep(0.02, 0.0, abs(sdGem(p * 1.9))) * 0.6;
            gem *= 0.55 + 0.45 * max(awake, progress);

            // 裂痕：从中心往外长，潜力越多长得越远。
            vec2 g = p * 9.0;
            vec2 ip = floor(g); vec2 fp = fract(g);
            float f1 = 8.0; float f2 = 8.0; vec2 cell = vec2(0.0);
            for (int y = -1; y <= 1; y++) {
                for (int x = -1; x <= 1; x++) {
                    vec2 o = vec2(float(x), float(y));
                    vec2 r = o + hash2(ip + o) - fp;
                    float dd = dot(r, r);
                    if (dd < f1) { f2 = f1; f1 = dd; cell = ip + o; } else if (dd < f2) { f2 = dd; }
                }
            }
            float edge = sqrt(f2) - sqrt(f1);
            float reveal = step(hash1(cell) * 0.35 + length(p) * 2.2, progress * 1.25);
            float crack = (1.0 - smoothstep(0.0, 0.07, edge)) * reveal;
            float halo = (1.0 - smoothstep(0.0, 0.32, edge)) * reveal;
            float glow = 0.45 + 0.55 * awake + flash + burst * (0.5 + 0.5 * sin(t * 7.0));
            gem += vec3(0.55, 0.20, 0.95) * halo * 0.55 * glow;
            gem = mix(gem, vec3(1.0, 0.86, 1.0), crack * clamp(glow, 0.0, 1.0));
            gem += vec3(0.6, 0.3, 1.0) * flash * 0.6;

            float rim = 1.0 - smoothstep(0.0, 0.011, abs(d));
            vec3 gold = mix(vec3(0.45, 0.33, 0.16), vec3(0.95, 0.78, 0.42), lit) * (0.7 + 0.3 * max(awake, progress));
            float inside = 1.0 - smoothstep(-0.004, 0.004, d);

            // 未来悟饭的决意：同一颗宝石换成钢蓝底、金色裂光，火换成超赛的金橙色。
            vec3 goldFire = mix(vec3(0.12, 0.04, 0.0), vec3(0.95, 0.5, 0.1), smoothstep(0.25, 0.6, inten));
            goldFire = mix(goldFire, vec3(1.0, 0.9, 0.55), smoothstep(0.72, 0.95, inten));
            fireCol = mix(fireCol, goldFire, future);
            float lum = clamp(dot(gem, vec3(0.35, 0.45, 0.2)) * 1.5, 0.0, 1.0);
            vec3 steel = mix(vec3(0.03, 0.05, 0.10), vec3(0.28, 0.46, 0.74), smoothstep(0.0, 0.4, lum));
            steel = mix(steel, vec3(1.0, 0.86, 0.42), smoothstep(0.4, 0.85, lum));
            gem = mix(gem, steel, future);
            vec3 col = mix(fireCol, gem, inside);
            col = mix(col, gold, rim);
            float a = max(max(inside, rim), fireA);
            COLOR = vec4(col, a);
        }
        """;

    private static Shader _shader;

    private ShaderMaterial _material;
    private Label _label;
    private int _potential = -1;
    private int _threshold = 4;
    private int _burstAt = 10;
    private float _awake;
    private float _flame;
    private float _flash;
    private bool _future;

    public static GohanPotentialSeal Create(Font font)
    {
        _shader ??= new Shader { Code = ShaderCode };
        var seal = new GohanPotentialSeal
        {
            Name = "GohanPotentialSeal",
            Size = new Vector2(Side, Side),
            PivotOffset = new Vector2(Side * 0.5f, Side * 0.66f),
            MouseFilter = MouseFilterEnum.Ignore,
        };
        seal._material = new ShaderMaterial { Shader = _shader };
        seal.AddChild(new ColorRect { Size = new Vector2(Side, Side), Material = seal._material, MouseFilter = MouseFilterEnum.Ignore });
        seal._label = new Label
        {
            Size = new Vector2(Side, 40f),
            Position = new Vector2(0f, Side * 0.66f - 22f),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        if (font != null)
        {
            seal._label.AddThemeFontOverride("font", font);
        }

        seal._label.AddThemeFontSizeOverride("font_size", 30);
        seal._label.AddThemeColorOverride("font_color", new Color(1f, 0.95f, 1f));
        seal._label.AddThemeColorOverride("font_outline_color", new Color(0.16f, 0.03f, 0.25f));
        seal._label.AddThemeConstantOverride("outline_size", 9);
        seal.AddChild(seal._label);
        return seal;
    }

    /// <summary>未来悟饭时宝石改显示决意（钢蓝配金）；切换时重置计数免得误播碎裂。</summary>
    public void SetFuture(bool future)
    {
        if (future == _future)
        {
            return;
        }

        _future = future;
        _potential = -1;
        _material.SetShaderParameter("future", future ? 1f : 0f);
        _label.AddThemeColorOverride("font_outline_color", future ? new Color(0.04f, 0.08f, 0.18f) : new Color(0.16f, 0.03f, 0.25f));
    }

    public void SetState(int potential, int threshold, int burstAt)
    {
        _threshold = threshold;
        _burstAt = burstAt;
        if (potential == _potential)
        {
            return;
        }

        var old = _potential;
        _potential = potential;
        _label.Text = potential.ToString();
        if (old < 0)
        {
            _awake = potential >= threshold ? 1f : 0f;
            return;
        }

        if (old < threshold && potential >= threshold)
        {
            Shatter();
        }
        else if (potential > old)
        {
            _flash = Mathf.Max(_flash, 0.5f);
            Punch(1.08f);
        }
        else
        {
            Punch(0.94f);
        }
    }

    public override void _Process(double delta)
    {
        var dt = (float)delta;
        var p = Mathf.Max(_potential, 0);
        var awakeTarget = p >= _threshold ? 1f : 0f;
        var flameTarget = p <= 0 ? 0f : p >= _threshold ? 0.45f + 0.55f * Mathf.Clamp((p - _threshold) / (float)(_burstAt - _threshold), 0f, 1f) : 0.12f + 0.18f * p / _threshold;
        _awake = Mathf.MoveToward(_awake, awakeTarget, dt * 3f);
        _flame = Mathf.Lerp(_flame, flameTarget, 1f - Mathf.Exp(-dt * 4f));
        _flash = Mathf.MoveToward(_flash, 0f, dt * 2.2f);
        _material.SetShaderParameter("progress", Mathf.Clamp(p / (float)_burstAt, 0f, 1f));
        _material.SetShaderParameter("awake", _awake);
        _material.SetShaderParameter("flame", _flame);
        _material.SetShaderParameter("flash", _flash);
        _material.SetShaderParameter("burst", p >= _burstAt ? 1f : 0f);
    }

    private void Punch(float peak)
    {
        var tw = CreateTween();
        tw.TweenProperty(this, "scale", Vector2.One * peak, 0.08f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        tw.TweenProperty(this, "scale", Vector2.One, 0.22f).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
    }

    // 碎封：一圈紫色碎片崩出去，宝石亮一下再收住。
    private void Shatter()
    {
        _flash = 1.4f;
        Punch(1.22f);
        var center = new Vector2(Side * 0.5f, Side * 0.66f);
        for (var i = 0; i < 9; i++)
        {
            var a = i * Mathf.Tau / 9f + 0.3f;
            var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            var shard = new Polygon2D
            {
                Polygon = [new Vector2(0f, -9f), new Vector2(5f, 4f), new Vector2(-4f, 6f)],
                Color = _future
                    ? (i % 2 == 0 ? new Color(1f, 0.88f, 0.45f) : new Color(0.35f, 0.55f, 0.85f))
                    : (i % 2 == 0 ? new Color(0.85f, 0.6f, 1f) : new Color(0.45f, 0.15f, 0.75f)),
                Position = center + dir * 18f,
                Rotation = a,
            };
            AddChild(shard);
            var tw = shard.CreateTween().SetParallel();
            tw.TweenProperty(shard, "position", center + dir * (62f + i % 3 * 10f), 0.45f).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
            tw.TweenProperty(shard, "rotation", a + 2.5f, 0.45f);
            tw.TweenProperty(shard, "modulate:a", 0f, 0.45f).SetDelay(0.1f);
            tw.Chain().TweenCallback(Callable.From(shard.QueueFree));
        }
    }
}
