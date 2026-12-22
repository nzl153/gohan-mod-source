using Godot;

namespace GohanMod.GohanCode.Fx;

/// <summary>爆裂魔闪光：头顶聚一颗金色星芒球、白色气旋卷着转；觉醒面光柱冲天后闪光砸向敌群，敌人头上转晕眩星。只依赖 Godot。</summary>
public static class GohanMasenkoFx
{
    public static readonly Color Gold = new(1f, 0.78f, 0.22f);
    private static readonly Color Pale = new(1f, 0.96f, 0.78f);

    private static float Rand(float a, float b) => Mathf.Lerp(a, b, GD.Randf());

    private static Node2D Holder(Node2D layer, Vector2 at, int z, float life)
    {
        var holder = new Node2D { ZIndex = z };
        layer.AddChild(holder);
        holder.GlobalScale = Vector2.One;
        holder.GlobalRotation = 0f;
        holder.GlobalPosition = at;
        GohanFxKit.FreeLater(holder, life);
        return holder;
    }

    private static Sprite2D Glow(Node2D parent, Texture2D tex, Color tint, Vector2 scale)
    {
        var s = new Sprite2D { Texture = tex, Material = GohanFxKit.Additive(), Modulate = tint, Scale = scale };
        parent.AddChild(s);
        return s;
    }

    /// <summary>聚球：charge 秒内从小长到 radius，星芒旋转、气旋绕着转、金点往里吸；到点后保持 hold 秒再消失（光束接手）。</summary>
    public static void Orb(Node2D layer, Vector2 at, float radius, float charge, float hold)
    {
        var life = charge + hold + 0.2f;
        var holder = Holder(layer, at, 32, life + 0.1f);
        var k = radius / 64f;

        var halo = Glow(holder, GohanFxKit.SoftDot, Gold with { A = 0.85f }, Vector2.One * 0.2f * k);
        var core = Glow(holder, GohanFxKit.SoftDot, Colors.White, Vector2.One * 0.1f * k);
        foreach (var (s, to) in new[] { (halo, 2.6f), (core, 1.1f) })
        {
            var tw = s.CreateTween();
            tw.TweenProperty(s, "scale", Vector2.One * to * k, charge).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.In);
            for (var i = 0; i < 4; i++)
            {
                tw.TweenProperty(s, "scale", Vector2.One * to * k * (i % 2 == 0 ? 1.12f : 0.95f), hold / 4f);
            }

            tw.TweenProperty(s, "modulate:a", 0f, 0.2f);
        }

        // 星芒：两层尖刺反向转，亮白里透金。
        for (var layerIdx = 0; layerIdx < 2; layerIdx++)
        {
            var star = new Polygon2D
            {
                Polygon = Star(layerIdx == 0 ? 10 : 7, radius * (layerIdx == 0 ? 1.9f : 1.4f), radius * 0.35f),
                Color = layerIdx == 0 ? Gold with { A = 0.85f } : Pale,
                Material = GohanFxKit.Additive(),
                Scale = Vector2.One * 0.1f,
            };
            holder.AddChild(star);
            var dir = layerIdx == 0 ? 1f : -1f;
            var tw = star.CreateTween().SetParallel();
            tw.TweenProperty(star, "scale", Vector2.One, charge).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
            tw.TweenProperty(star, "rotation", dir * 3.5f, charge + hold);
            tw.TweenProperty(star, "modulate:a", 0f, 0.15f).SetDelay(charge + hold);
        }

        // 白色气旋：几道弧线绕着球转，越转越紧。
        for (var i = 0; i < 4; i++)
        {
            var arc = new Line2D { Width = radius * 0.16f, DefaultColor = new Color(1f, 1f, 1f, 0.55f), Material = GohanFxKit.Additive(), BeginCapMode = Line2D.LineCapMode.Round, EndCapMode = Line2D.LineCapMode.Round };
            var pts = new Vector2[12];
            for (var p = 0; p < pts.Length; p++)
            {
                var a = p / (float)(pts.Length - 1) * 2.2f;
                pts[p] = new Vector2(Mathf.Cos(a), Mathf.Sin(a) * 0.55f) * radius * 2.6f;
            }

            arc.Points = pts;
            arc.Rotation = i * Mathf.Tau / 4f;
            arc.Modulate = new Color(1f, 1f, 1f, 0f);
            holder.AddChild(arc);
            var tw = arc.CreateTween().SetParallel();
            tw.TweenProperty(arc, "modulate:a", 1f, 0.12f);
            tw.TweenProperty(arc, "rotation", arc.Rotation + 6f, charge + hold);
            tw.TweenProperty(arc, "scale", Vector2.One * 0.55f, charge + hold).SetTrans(Tween.TransitionType.Sine);
            tw.TweenProperty(arc, "modulate:a", 0f, 0.15f).SetDelay(charge + hold - 0.05f);
        }

        // 金点从四周吸进来。
        for (var i = 0; i < 18; i++)
        {
            var a = Rand(0f, Mathf.Tau);
            var from = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius * Rand(3f, 5f);
            var speck = Glow(holder, GohanFxKit.SoftDot, Gold with { A = 0f }, Vector2.One * Rand(0.06f, 0.12f));
            speck.Position = from;
            var delay = Rand(0f, charge * 0.7f);
            var tw = speck.CreateTween().SetParallel();
            tw.TweenProperty(speck, "modulate:a", 1f, 0.05f).SetDelay(delay);
            tw.TweenProperty(speck, "position", Vector2.Zero, 0.3f).SetDelay(delay).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
            tw.TweenProperty(speck, "modulate:a", 0f, 0.05f).SetDelay(delay + 0.28f);
        }
    }

    /// <summary>光柱冲天之后，金白闪光从天上砸到敌人那片，光柱雨落下；heads 非空时头上转晕眩星。</summary>
    public static void SkyFall(Node2D layer, Vector2 groupCenter, float width, float groundY, Vector2[] heads, float delay)
    {
        var holder = Holder(layer, new Vector2(groupCenter.X, groundY), 38, delay + 2.4f);
        var top = -1400f;

        // 闪光：中间亮、两侧和上方淡出，别出硬边方块。
        var warm = new Color(1f, 0.95f, 0.8f);
        var flash = new Polygon2D
        {
            Polygon = [new(-width * 1.3f, top), new(0f, top), new(width * 1.3f, top), new(width * 1.3f, 60f), new(0f, 60f), new(-width * 1.3f, 60f)],
            VertexColors = [warm with { A = 0f }, warm with { A = 0.25f }, warm with { A = 0f }, warm with { A = 0f }, warm, warm with { A = 0f }],
            Modulate = new Color(1f, 1f, 1f, 0f),
            Material = GohanFxKit.Additive(),
        };
        holder.AddChild(flash);
        var ft = flash.CreateTween();
        ft.TweenInterval(delay);
        ft.TweenProperty(flash, "modulate:a", 0.9f, 0.04f);
        ft.TweenProperty(flash, "modulate:a", 0f, 0.5f).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.Out);

        for (var i = 0; i < 14; i++)
        {
            var x = Rand(-width, width);
            var w = Rand(16f, 46f);
            var shaft = new Polygon2D
            {
                Polygon = [new(x - w, top), new(x + w, top), new(x + w * 0.3f, 0f), new(x - w * 0.3f, 0f)],
                Color = (i % 3 == 0 ? Colors.White : Gold) with { A = 0f },
                Material = GohanFxKit.Additive(),
            };
            holder.AddChild(shaft);
            var d = delay + Rand(0f, 0.18f);
            var tw = shaft.CreateTween();
            tw.TweenInterval(d);
            tw.TweenProperty(shaft, "color:a", 0.9f, 0.03f);
            tw.TweenProperty(shaft, "color:a", 0f, 0.3f);
            var splash = Glow(holder, GohanFxKit.Ring, Pale with { A = 0f }, new Vector2(0.2f, 0.06f));
            splash.Position = new Vector2(x, 0f);
            var st = splash.CreateTween();
            st.TweenInterval(d + 0.03f);
            st.TweenProperty(splash, "modulate:a", 0.9f, 0.01f);
            st.Parallel().TweenProperty(splash, "scale", new Vector2(1.6f, 0.42f), 0.3f).SetTrans(Tween.TransitionType.Expo).SetEase(Tween.EaseType.Out);
            st.TweenProperty(splash, "modulate:a", 0f, 0.2f);
        }

        var dust = Holder(layer, new Vector2(groupCenter.X, groundY), 30, delay + 1.5f);
        dust.GetTree().CreateTimer(delay).Timeout += () =>
        {
            if (GodotObject.IsInstanceValid(dust))
            {
                GohanFxKit.SpawnGroundDust(dust, Vector2.Zero, 16, width * 1.2f, new Color(0.9f, 0.85f, 0.7f, 0.5f), 0.9f);
            }
        };

        foreach (var head in heads)
        {
            StunStars(layer, head, delay + 0.25f);
        }
    }

    /// <summary>晕眩星：三颗黄星在头顶绕椭圆转。</summary>
    public static void StunStars(Node2D layer, Vector2 head, float delay)
    {
        var holder = Holder(layer, head, 39, delay + 1.7f);
        for (var i = 0; i < 3; i++)
        {
            var star = new Polygon2D { Polygon = Star(5, 15f, 6.5f), Color = new Color(1f, 0.9f, 0.3f, 0f) };
            star.AddChild(new Polygon2D { Polygon = Star(5, 9f, 4f), Color = new Color(1f, 1f, 0.85f) });
            holder.AddChild(star);
            var phase = i * Mathf.Tau / 3f;
            var tw = star.CreateTween();
            tw.TweenInterval(delay);
            tw.TweenProperty(star, "color:a", 1f, 0.08f);
            tw.TweenMethod(Callable.From<float>(t =>
            {
                if (GodotObject.IsInstanceValid(star))
                {
                    var a = phase + t * Mathf.Tau * 2f;
                    star.Position = new Vector2(Mathf.Cos(a) * 42f, Mathf.Sin(a) * 12f);
                    star.ZIndex = Mathf.Sin(a) > 0f ? 1 : 0;
                    star.Rotation = t * 6f;
                }
            }), 0f, 1f, 1.3f);
            tw.TweenProperty(star, "modulate:a", 0f, 0.2f);
        }
    }

    private static Vector2[] Star(int points, float outer, float inner)
    {
        var pts = new Vector2[points * 2];
        for (var i = 0; i < pts.Length; i++)
        {
            var r = i % 2 == 0 ? outer : inner;
            var a = i * Mathf.Pi / points - Mathf.Pi / 2f;
            pts[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
        }

        return pts;
    }
}
