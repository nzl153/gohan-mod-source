using Godot;

namespace GohanMod.GohanCode.Fx;

// 五张稀有牌的演出：沙鲁游戏擂台、16号的遗言、悟空的信任、最长老的潜力解放、不屈。
public static partial class GohanStoryFx
{
    private static Shader _glowSilhouette;

    // 加色剪影：叠在人身上是"发光变亮"，不会把深色衣服染灰。
    private static ShaderMaterial GlowSilhouette(Color tint)
    {
        _glowSilhouette ??= new Shader
        {
            Code = """
                shader_type canvas_item;
                render_mode blend_add;
                uniform vec4 tint : source_color = vec4(1.0);
                void fragment() {
                    float a = texture(TEXTURE, UV).a * COLOR.a;
                    COLOR = vec4(tint.rgb * a, a);
                }
                """,
        };
        var material = new ShaderMaterial { Shader = _glowSilhouette };
        material.SetShaderParameter("tint", tint);
        return material;
    }

    private static Sprite2D Overlay(Node2D holder, Sprite2D model, Color tint, float alpha)
    {
        var copy = GohanFxKit.CopyLook(model);
        copy.Material = GlowSilhouette(tint);
        copy.Modulate = new Color(1f, 1f, 1f, alpha);
        holder.AddChild(copy);
        copy.GlobalTransform = model.GlobalTransform;
        copy.GlobalPosition = model.GlobalPosition;
        return copy;
    }

    // ───────────────────────── 沙鲁游戏 ─────────────────────────

    /// <summary>沙鲁游戏：脚下一块石砌擂台从上方砸下来铺开，四角闪光、尘土翻起，人身上一道金光。</summary>
    public static void CellRing(Node2D layer, Sprite2D model, Vector2 foot, Vector2 center, Vector2 size)
    {
        var stone = new Color(0.82f, 0.79f, 0.7f);
        var w = size.X * 1.55f;
        var d = size.X * 0.36f;
        var back = Behind(layer, model, 2.0f);
        var ring = new Node2D { Position = foot + new Vector2(0f, size.Y * 0.02f), Scale = Vector2.One * 1.35f, Modulate = new Color(1f, 1f, 1f, 0f) };
        back.AddChild(ring);
        Vector2[] top = [new(-w * 0.5f, -d * 0.5f), new(w * 0.5f, -d * 0.5f), new(w * 0.58f, d * 0.5f), new(-w * 0.58f, d * 0.5f)];
        ring.AddChild(new Polygon2D { Polygon = top, Color = stone with { A = 0.55f } });
        ring.AddChild(new Polygon2D
        {
            Polygon = [top[3], top[2], top[2] + new Vector2(0f, d * 0.28f), top[3] + new Vector2(0f, d * 0.28f)],
            Color = new Color(0.45f, 0.42f, 0.38f, 0.75f),
        });
        for (var i = 1; i < 6; i++)
        {
            var t = i / 6f;
            ring.AddChild(new Line2D { Points = [top[0].Lerp(top[1], t), top[3].Lerp(top[2], t)], Width = 2f, DefaultColor = new Color(0.4f, 0.37f, 0.33f, 0.6f) });
        }

        for (var i = 1; i < 3; i++)
        {
            var t = i / 3f;
            ring.AddChild(new Line2D { Points = [top[0].Lerp(top[3], t), top[1].Lerp(top[2], t)], Width = 2f, DefaultColor = new Color(0.4f, 0.37f, 0.33f, 0.6f) });
        }

        ring.AddChild(new Line2D { Points = [.. top, top[0]], Width = 3f, DefaultColor = new Color(0.95f, 0.92f, 0.82f, 0.9f) });

        var slam = ring.CreateTween().SetParallel();
        slam.TweenProperty(ring, "modulate:a", 1f, 0.12f);
        slam.TweenProperty(ring, "scale", Vector2.One, 0.2f).SetTrans(Tween.TransitionType.Expo).SetEase(Tween.EaseType.In);
        slam.Chain().TweenInterval(1.1f);
        slam.Chain().TweenProperty(ring, "modulate:a", 0f, 0.5f);

        var ground = Holder(layer, foot, model.ZIndex + 1, 1.8f);
        var dust = ground.CreateTween();
        dust.TweenInterval(0.2f);
        dust.TweenCallback(Callable.From(() =>
        {
            GohanFxKit.SpawnGroundDust(ground, Vector2.Zero, 14, w * 0.7f, new Color(0.78f, 0.74f, 0.66f, 0.5f), 0.9f);
            GohanFxKit.SpawnDebris(ground, Vector2.Zero, 10, w * 0.5f, size.Y * 0.35f, 0.8f, 0.1f);
            foreach (var corner in top)
            {
                var flash = Glow(ground, AngerGold with { A = 0.95f }, corner + new Vector2(0f, size.Y * 0.02f), Vector2.One * 0.5f);
                var ft = flash.CreateTween().SetParallel();
                ft.TweenProperty(flash, "scale", Vector2.One * 1.4f, 0.3f).SetTrans(Tween.TransitionType.Expo).SetEase(Tween.EaseType.Out);
                ft.TweenProperty(flash, "modulate:a", 0f, 0.35f);
            }
        }));

        var front = Holder(layer, Vector2.Zero, model.ZIndex + 1, 1.4f);
        var gleam = Overlay(front, model, new Color(1f, 0.8f, 0.35f), 0f);
        var gt = gleam.CreateTween();
        gt.TweenInterval(0.24f);
        gt.TweenProperty(gleam, "modulate:a", 0.6f, 0.05f);
        gt.TweenProperty(gleam, "modulate:a", 0f, 0.6f).SetTrans(Tween.TransitionType.Sine);
    }

    // ───────────────────────── 16号的遗言 ─────────────────────────

    /// <summary>16号的遗言：身后几只小鸟扑腾着飞走，静了一拍，人身上白光一闪，超二的电弧噼啪炸开。</summary>
    public static void SixteenWords(Node2D layer, Sprite2D model, Vector2 center, Vector2 size)
    {
        var back = Behind(layer, model, 2.2f);
        for (var i = 0; i < 9; i++)
        {
            var start = center + new Vector2(Rand(-0.35f, 0.35f) * size.X, Rand(-0.1f, 0.25f) * size.Y);
            var span = Rand(16f, 26f);
            var bird = new Line2D
            {
                Points = [new(-span, -span * 0.45f), new(-span * 0.35f, -span * 0.1f), new(0f, span * 0.15f), new(span * 0.35f, -span * 0.1f), new(span, -span * 0.45f)],
                Width = 4.5f,
                DefaultColor = new Color(0.95f, 0.97f, 1f, 0f),
                JointMode = Line2D.LineJointMode.Round,
                Position = start,
            };
            back.AddChild(bird);
            var delay = Rand(0f, 0.35f);
            var to = start + new Vector2(Rand(-1f, 1f) * size.X * 0.9f, -size.Y * Rand(0.7f, 1.1f));
            var tw = bird.CreateTween().SetParallel();
            tw.TweenProperty(bird, "default_color:a", 0.9f, 0.1f).SetDelay(delay);
            tw.TweenProperty(bird, "position", to, 1.2f).SetDelay(delay).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.Out);
            tw.TweenProperty(bird, "default_color:a", 0f, 0.4f).SetDelay(delay + 0.8f);
            var flap = bird.CreateTween().SetLoops(6);
            flap.TweenProperty(bird, "scale:y", -0.6f, 0.09f);
            flap.TweenProperty(bird, "scale:y", 1f, 0.09f);
        }

        const float snap = 0.75f;
        var front = Holder(layer, Vector2.Zero, model.ZIndex + 1, 2.2f);
        var wash = Overlay(front, model, Colors.White, 0f);
        var wt = wash.CreateTween();
        wt.TweenInterval(snap);
        wt.TweenProperty(wash, "modulate:a", 1f, 0.03f);
        wt.TweenProperty(wash, "modulate:a", 0f, 0.4f);

        for (var i = 0; i < 9; i++)
        {
            var at = center + new Vector2(Rand(-0.45f, 0.45f) * size.X, Rand(-0.45f, 0.4f) * size.Y);
            var line = BoltLine(at, Rand(70f, 130f), Rand(0f, Mathf.Tau));
            line.Width = 3f;
            line.DefaultColor = new Color(0.8f, 0.93f, 1f);
            line.Modulate = new Color(1f, 1f, 1f, 0f);
            front.AddChild(line);
            var tw = line.CreateTween();
            tw.TweenInterval(snap + Rand(0f, 0.7f));
            tw.TweenProperty(line, "modulate:a", 1f, 0.02f);
            tw.TweenProperty(line, "modulate:a", 0.15f, 0.05f);
            tw.TweenProperty(line, "modulate:a", 1f, 0.02f);
            tw.TweenProperty(line, "modulate:a", 0f, 0.15f);
        }

        var burst = Holder(layer, center, model.ZIndex + 2, 1.6f);
        var ring = Glow(burst, AngerGold with { A = 0f }, Vector2.Zero, Vector2.One * 0.5f, ring: true);
        var rt = ring.CreateTween();
        rt.TweenInterval(snap);
        rt.TweenProperty(ring, "modulate:a", 1f, 0.02f);
        rt.Parallel().TweenProperty(ring, "scale", Vector2.One * 4.5f, 0.45f).SetTrans(Tween.TransitionType.Expo).SetEase(Tween.EaseType.Out);
        rt.Parallel().TweenProperty(ring, "modulate:a", 0f, 0.45f).SetDelay(0.05f);
    }

    // ───────────────────────── 悟空的信任 ─────────────────────────

    /// <summary>悟空的信任：身后暖橙色的光慢慢亮起，一个更高大的橙色身影在背后站了一会儿，人身上回暖一下。</summary>
    public static void GokusTrust(Node2D layer, Sprite2D model, Vector2 center, Vector2 size)
    {
        var orange = new Color(1f, 0.6f, 0.2f);
        var back = Behind(layer, model, 2.2f);
        var halo = Glow(back, orange with { A = 0f }, center - new Vector2(0f, size.Y * 0.1f), new Vector2(size.X, size.Y) / 90f);
        var ht = halo.CreateTween();
        ht.TweenProperty(halo, "modulate:a", 0.55f, 0.45f).SetTrans(Tween.TransitionType.Sine);
        ht.TweenInterval(0.6f);
        ht.TweenProperty(halo, "modulate:a", 0f, 0.7f).SetTrans(Tween.TransitionType.Sine);

        var figure = Overlay(back, model, new Color(1f, 0.72f, 0.35f), 0f);
        var facing = GohanFxKit.FacingSign(model);
        var basePos = model.GlobalPosition;
        figure.GlobalScale = model.GlobalScale * 1.18f;
        figure.GlobalPosition = basePos + new Vector2(-facing * size.X * 0.32f, -size.Y * 0.1f);
        var ft = figure.CreateTween().SetParallel();
        ft.TweenProperty(figure, "modulate:a", 0.7f, 0.5f).SetTrans(Tween.TransitionType.Sine);
        ft.TweenProperty(figure, "global_position", figure.GlobalPosition + new Vector2(facing * size.X * 0.08f, 0f), 1.6f).SetTrans(Tween.TransitionType.Sine);
        ft.TweenProperty(figure, "modulate:a", 0f, 0.6f).SetDelay(1.0f);

        var front = Holder(layer, Vector2.Zero, model.ZIndex + 1, 1.8f);
        var warm = Overlay(front, model, new Color(1f, 0.6f, 0.25f), 0f);
        var wt = warm.CreateTween();
        wt.TweenInterval(0.5f);
        wt.TweenProperty(warm, "modulate:a", 0.4f, 0.25f);
        wt.TweenProperty(warm, "modulate:a", 0f, 0.7f);

        for (var i = 0; i < 16; i++)
        {
            var start = center + new Vector2(Rand(-0.6f, 0.6f) * size.X, Rand(-0.5f, 0.4f) * size.Y);
            var mote = Glow(front, new Color(1f, 0.8f, 0.45f, 0f), start, Vector2.One * Rand(0.05f, 0.11f));
            var delay = Rand(0.3f, 1.0f);
            var tw = mote.CreateTween().SetParallel();
            tw.TweenProperty(mote, "modulate:a", Rand(0.5f, 0.9f), 0.2f).SetDelay(delay);
            tw.TweenProperty(mote, "position:y", start.Y - Rand(60f, 140f), 1.1f).SetDelay(delay).SetTrans(Tween.TransitionType.Sine);
            tw.TweenProperty(mote, "modulate:a", 0f, 0.4f).SetDelay(delay + 0.7f);
        }
    }

    // ───────────────────────── 最长老的潜力解放 ─────────────────────────

    /// <summary>最长老的潜力解放：头顶浮着一团白光（长老的手），一下一下往下滴光，最后整个人亮起来，波纹向外推开。</summary>
    public static void GuruAwakening(Node2D layer, Sprite2D model, Vector2 center, Vector2 size)
    {
        var head = center - new Vector2(0f, size.Y * 0.5f);
        var palmAt = head - new Vector2(0f, size.Y * 0.14f);
        var front = Holder(layer, Vector2.Zero, model.ZIndex + 2, 2.4f);
        var palm = Glow(front, new Color(1f, 0.98f, 0.9f, 0f), palmAt, new Vector2(1.5f, 0.75f));
        var pt = palm.CreateTween();
        pt.TweenProperty(palm, "modulate:a", 0.85f, 0.25f);
        for (var k = 0; k < 3; k++)
        {
            pt.TweenProperty(palm, "scale", new Vector2(1.8f, 0.9f), 0.12f);
            pt.TweenProperty(palm, "scale", new Vector2(1.5f, 0.75f), 0.18f);
        }

        pt.TweenProperty(palm, "modulate:a", 0f, 0.4f);

        for (var k = 0; k < 3; k++)
        {
            for (var i = 0; i < 5; i++)
            {
                var x = Rand(-0.25f, 0.25f) * size.X;
                var drop = new Line2D
                {
                    Points = [Vector2.Zero, new Vector2(0f, size.Y * 0.18f)],
                    Width = Rand(2f, 4f),
                    DefaultColor = new Color(0.95f, 0.97f, 1f, 0f),
                    Material = GohanFxKit.Additive(),
                    Position = palmAt + new Vector2(x, 0f),
                };
                front.AddChild(drop);
                var delay = 0.25f + k * 0.3f + Rand(0f, 0.12f);
                var tw = drop.CreateTween().SetParallel();
                tw.TweenProperty(drop, "default_color:a", 0.9f, 0.04f).SetDelay(delay);
                tw.TweenProperty(drop, "position:y", center.Y, 0.35f).SetDelay(delay).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
                tw.TweenProperty(drop, "default_color:a", 0f, 0.15f).SetDelay(delay + 0.25f);
            }
        }

        const float bloom = 1.2f;
        var body = Holder(layer, Vector2.Zero, model.ZIndex + 1, 2.4f);
        var lit = Overlay(body, model, Colors.White, 0f);
        var lt = lit.CreateTween();
        lt.TweenInterval(0.3f);
        lt.TweenProperty(lit, "modulate:a", 0.25f, bloom - 0.3f);
        lt.TweenProperty(lit, "modulate:a", 0.8f, 0.04f);
        lt.TweenProperty(lit, "modulate:a", 0f, 0.6f);

        for (var i = 0; i < 3; i++)
        {
            var ring = Glow(front, new Color(0.9f, 0.95f, 1f, 0f), center, Vector2.One * 0.5f, ring: true);
            var rt = ring.CreateTween();
            rt.TweenInterval(bloom + i * 0.12f);
            rt.TweenProperty(ring, "modulate:a", 0.9f - i * 0.2f, 0.02f);
            rt.Parallel().TweenProperty(ring, "scale", Vector2.One * (3.5f + i), 0.6f).SetTrans(Tween.TransitionType.Expo).SetEase(Tween.EaseType.Out);
            rt.Parallel().TweenProperty(ring, "modulate:a", 0f, 0.6f).SetDelay(0.05f);
        }
    }

    // ───────────────────────── 不屈 ─────────────────────────

    /// <summary>不屈：身上红光咚、咚跳两下像心跳，脚下地面裂开，火星从脚下往上窜。</summary>
    public static void Unyielding(Node2D layer, Sprite2D model, Vector2 foot, Vector2 center, Vector2 size)
    {
        var red = new Color(0.95f, 0.18f, 0.12f);
        var front = Holder(layer, Vector2.Zero, model.ZIndex + 1, 2.0f);
        var pulse = Overlay(front, model, red, 0f);
        var pt = pulse.CreateTween();
        pt.TweenProperty(pulse, "modulate:a", 0.55f, 0.04f);
        pt.TweenProperty(pulse, "modulate:a", 0.05f, 0.18f);
        pt.TweenProperty(pulse, "modulate:a", 0.7f, 0.04f);
        pt.TweenProperty(pulse, "modulate:a", 0f, 0.5f);

        var rings = Holder(layer, center, model.ZIndex + 2, 1.4f);
        for (var i = 0; i < 2; i++)
        {
            var ring = Glow(rings, red with { A = 0f }, Vector2.Zero, Vector2.One * 0.6f, ring: true);
            var rt = ring.CreateTween();
            rt.TweenInterval(i * 0.22f);
            rt.TweenProperty(ring, "modulate:a", 0.9f, 0.02f);
            rt.Parallel().TweenProperty(ring, "scale", Vector2.One * (2.6f + i), 0.4f).SetTrans(Tween.TransitionType.Expo).SetEase(Tween.EaseType.Out);
            rt.Parallel().TweenProperty(ring, "modulate:a", 0f, 0.4f).SetDelay(0.05f);
        }

        Menace(layer, model, foot, center, size, false);

        var embers = Holder(layer, foot, model.ZIndex + 2, 2.0f);
        for (var i = 0; i < 24; i++)
        {
            var start = new Vector2(Rand(-0.5f, 0.5f) * size.X, Rand(-6f, 6f));
            var tint = i % 3 == 0 ? AngerGold : new Color(1f, 0.4f, 0.15f);
            var ember = Glow(embers, tint with { A = 0f }, start, Vector2.One * Rand(0.04f, 0.09f));
            var delay = 0.25f + Rand(0f, 0.6f);
            var tw = ember.CreateTween().SetParallel();
            tw.TweenProperty(ember, "modulate:a", 1f, 0.05f).SetDelay(delay);
            tw.TweenProperty(ember, "position", start + new Vector2(Rand(-40f, 40f), -size.Y * Rand(0.5f, 1f)), 0.9f).SetDelay(delay).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
            tw.TweenProperty(ember, "modulate:a", 0f, 0.35f).SetDelay(delay + 0.55f);
        }
    }
}
