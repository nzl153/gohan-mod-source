using Godot;

namespace GohanMod.GohanCode.Presentation;

/// <summary>狂暴条：能量球右边一根暗红竖条，爪痕刻度，快满时整根脉动发红光。沙鲁期借给悲愤用，换成蓝白配色、每点一格。</summary>
public sealed partial class GohanRageGauge : Control
{
    private const float W = 34f;
    private const float H = 150f;

    private const string ShaderCode = """
        shader_type canvas_item;
        uniform float fill = 0.0;
        uniform float hot = 0.0;
        uniform float flash = 0.0;
        uniform float aspect = 0.2267;
        uniform float grief = 0.0;
        uniform int sections = 5;

        float hash1(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }
        float noise(vec2 p) {
            vec2 i = floor(p); vec2 f = fract(p); vec2 u = f * f * (3.0 - 2.0 * f);
            return mix(mix(hash1(i), hash1(i + vec2(1.0, 0.0)), u.x), mix(hash1(i + vec2(0.0, 1.0)), hash1(i + vec2(1.0, 1.0)), u.x), u.y);
        }
        float sdBox(vec2 p, vec2 b, float r) { vec2 q = abs(p) - b + r; return length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - r; }

        void fragment() {
            vec2 p = (UV - 0.5) * vec2(aspect, 1.0);
            float outer = sdBox(p, vec2(aspect * 0.5 - 0.02, 0.49), 0.06);
            float inner = sdBox(p, vec2(aspect * 0.5 - 0.06, 0.45), 0.04);
            float y = 1.0 - (UV.y - 0.05) / 0.9;
            float t = TIME;

            float n = noise(vec2(UV.x * 6.0, UV.y * 14.0 + t * 3.0)) * 0.6 + noise(vec2(UV.x * 13.0, UV.y * 30.0 + t * 5.0)) * 0.4;
            float level = fill + (n - 0.5) * 0.025;
            float filled = step(y, level) * step(inner, 0.0);
            vec3 low = mix(vec3(0.30, 0.02, 0.02), vec3(0.04, 0.10, 0.32), grief);
            vec3 high = mix(vec3(1.0, 0.28, 0.08), vec3(0.55, 0.85, 1.0), grief);
            vec3 liquid = mix(low, high, clamp(y / max(level, 0.01), 0.0, 1.0)) * (0.75 + 0.5 * n);
            liquid += mix(vec3(1.0, 0.6, 0.3), vec3(0.85, 0.95, 1.0), grief) * smoothstep(0.03, 0.0, abs(y - level)) * step(0.001, fill);
            float pulse = hot * (0.5 + 0.5 * sin(t * 8.0));
            liquid += mix(vec3(0.6, 0.05, 0.0), vec3(0.1, 0.35, 0.7), grief) * pulse + mix(vec3(1.0, 0.5, 0.3), vec3(0.7, 0.9, 1.0), grief) * flash;

            // 刻度：狂暴每 5 层一道斜爪痕，悲愤每点一道。
            float tick = 0.0;
            for (int i = 1; i < sections; i++) {
                float ty = float(i) / float(sections);
                float slant = y - ty - p.x * 0.35;
                tick = max(tick, (1.0 - smoothstep(0.0, 0.007, abs(slant))) * step(abs(p.x), aspect * 0.32));
            }

            vec3 back = mix(vec3(0.06, 0.015, 0.015), vec3(0.015, 0.03, 0.07), grief);
            vec3 col = mix(back, liquid, filled);
            col = mix(col, mix(vec3(0.02, 0.0, 0.0), vec3(0.0, 0.01, 0.04), grief), tick * 0.85);
            float frame = step(outer, 0.0) * (1.0 - step(inner, 0.0));
            vec3 frameCol = mix(mix(vec3(0.22, 0.05, 0.04), vec3(0.75, 0.18, 0.10), pulse), mix(vec3(0.10, 0.18, 0.32), vec3(0.45, 0.75, 1.0), pulse), grief);
            col = mix(col, frameCol, frame);
            float glow = (1.0 - smoothstep(0.0, 0.05, outer)) * step(0.0, outer) * (0.25 * hot + pulse * 0.6);
            float a = step(outer, 0.0);
            COLOR = vec4(mix(mix(vec3(1.0, 0.2, 0.05), vec3(0.4, 0.75, 1.0), grief), col, a), max(a, glow));
        }
        """;

    private static Shader _shader;

    private ShaderMaterial _material;
    private Label _label;
    private int _rage = -1;
    private int _threshold = 25;
    private float _fill;
    private float _flash;

    public static GohanRageGauge Create(Font font)
    {
        _shader ??= new Shader { Code = ShaderCode };
        var gauge = new GohanRageGauge
        {
            Name = "GohanRageGauge",
            Size = new Vector2(W, H),
            PivotOffset = new Vector2(W * 0.5f, H),
            MouseFilter = MouseFilterEnum.Ignore,
        };
        gauge._material = new ShaderMaterial { Shader = _shader };
        gauge._material.SetShaderParameter("aspect", W / H);
        gauge.AddChild(new ColorRect { Size = new Vector2(W, H), Material = gauge._material, MouseFilter = MouseFilterEnum.Ignore });
        gauge._label = new Label
        {
            Size = new Vector2(60f, 30f),
            Position = new Vector2(W * 0.5f - 30f, -30f),
            HorizontalAlignment = HorizontalAlignment.Center,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        if (font != null)
        {
            gauge._label.AddThemeFontOverride("font", font);
        }

        gauge._label.AddThemeFontSizeOverride("font_size", 22);
        gauge._label.AddThemeColorOverride("font_color", new Color(1f, 0.78f, 0.7f));
        gauge._label.AddThemeColorOverride("font_outline_color", new Color(0.25f, 0.02f, 0.02f));
        gauge._label.AddThemeConstantOverride("outline_size", 8);
        gauge.AddChild(gauge._label);
        return gauge;
    }

    private bool _grief;

    public void SetGriefMode(bool grief, int sections)
    {
        if (grief == _grief)
        {
            return;
        }

        _grief = grief;
        _rage = -1;
        _fill = 0f;
        _material.SetShaderParameter("grief", grief ? 1f : 0f);
        _material.SetShaderParameter("sections", grief ? sections : 5);
        _label.AddThemeColorOverride("font_color", grief ? new Color(0.78f, 0.9f, 1f) : new Color(1f, 0.78f, 0.7f));
        _label.AddThemeColorOverride("font_outline_color", grief ? new Color(0.02f, 0.08f, 0.22f) : new Color(0.25f, 0.02f, 0.02f));
    }

    public void SetState(int rage, int threshold)
    {
        _threshold = threshold;
        if (rage == _rage)
        {
            return;
        }

        if (_rage >= 0 && rage > _rage)
        {
            _flash = 0.6f;
        }

        _rage = rage;
        _label.Text = $"{rage}/{threshold}";
    }

    public override void _Process(double delta)
    {
        var dt = (float)delta;
        var target = Mathf.Clamp(Mathf.Max(_rage, 0) / (float)_threshold, 0f, 1f);
        _fill = Mathf.Lerp(_fill, target, 1f - Mathf.Exp(-dt * 6f));
        _flash = Mathf.MoveToward(_flash, 0f, dt * 2f);
        _material.SetShaderParameter("fill", _fill);
        _material.SetShaderParameter("hot", Mathf.Clamp((target - 0.75f) / 0.25f, 0f, 1f));
        _material.SetShaderParameter("flash", _flash);
    }
}
