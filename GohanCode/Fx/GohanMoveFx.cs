using Godot;

namespace GohanMod.GohanCode.Fx;

/// <summary>招式特效：护盾、气弹、扫腿、气浪、冲撞残影。只依赖 Godot，位置一律用全局坐标。</summary>
public static class GohanMoveFx
{
    private static readonly Color ShieldColor = new(0.62f, 0.42f, 1f);
    private static readonly Color KiColor = new(0.55f, 0.75f, 1f);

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

    private static Sprite2D Glow(Node2D parent, Color tint, float scale)
    {
        var s = new Sprite2D { Texture = GohanFxKit.SoftDot, Material = GohanFxKit.Additive(), Modulate = tint, Scale = Vector2.One * scale };
        parent.AddChild(s);
        return s;
    }

    // 护盾：身前一道竖着的弧形光幕，从窄到宽张开，边缘亮，停一下化成涟漪散掉。big 时整个人包进光罩。
    public static void Shield(Node2D layer, Vector2 bodyCenter, Vector2 bodySize, float facing, bool big)
    {
        var holder = Holder(layer, bodyCenter, 35, 1.0f);
        var h = bodySize.Y * (big ? 0.62f : 0.5f);
        var w = big ? bodySize.Y * 0.42f : h * 0.32f;
        var offset = big ? Vector2.Zero : new Vector2(facing * bodySize.X * 0.42f, 0f);
        var shape = new Vector2[28];
        var rim = new Vector2[big ? 29 : 15];
        for (var i = 0; i < shape.Length; i++)
        {
            var a = big ? i * Mathf.Tau / shape.Length : Mathf.Lerp(-Mathf.Pi / 2f, Mathf.Pi / 2f, i / (float)(shape.Length - 1));
            shape[i] = new Vector2(Mathf.Cos(a) * w * (big ? 1f : facing), Mathf.Sin(a) * h);
        }

        for (var i = 0; i < rim.Length; i++)
        {
            var a = big ? i * Mathf.Tau / (rim.Length - 1) : Mathf.Lerp(-Mathf.Pi / 2f, Mathf.Pi / 2f, i / (float)(rim.Length - 1));
            rim[i] = new Vector2(Mathf.Cos(a) * w * (big ? 1f : facing), Mathf.Sin(a) * h);
        }

        var body = new Node2D { Position = offset, Scale = new Vector2(0.15f, 0.85f) };
        holder.AddChild(body);
        body.AddChild(new Polygon2D { Polygon = shape, Color = ShieldColor with { A = 0.42f }, Material = GohanFxKit.Additive() });
        body.AddChild(new Line2D { Points = rim, Width = 7f, DefaultColor = ShieldColor with { A = 0.55f }, Material = GohanFxKit.Additive(), JointMode = Line2D.LineJointMode.Round });
        body.AddChild(new Line2D { Points = rim, Width = 2.5f, DefaultColor = new Color(0.95f, 0.9f, 1f), JointMode = Line2D.LineJointMode.Round });

        // 光幕上几道横纹往上流，看着是能量不是玻璃。
        for (var i = 0; i < 4; i++)
        {
            var y = Mathf.Lerp(-h * 0.7f, h * 0.7f, i / 3f);
            var span = w * Mathf.Sqrt(Mathf.Max(0f, 1f - y * y / (h * h)));
            var stripe = new Line2D
            {
                Points = big ? [new Vector2(-span, y), new Vector2(span, y)] : [new Vector2(0f, y), new Vector2(facing * span, y)],
                Width = 2f,
                DefaultColor = new Color(0.85f, 0.75f, 1f, 0.5f),
                Material = GohanFxKit.Additive(),
            };
            body.AddChild(stripe);
            var st = stripe.CreateTween();
            st.TweenProperty(stripe, "position:y", -h * 0.25f, 0.6f).SetDelay(i * 0.05f);
        }

        var tw = body.CreateTween();
        tw.TweenProperty(body, "scale", new Vector2(1.08f, 1.02f), 0.13f).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        tw.TweenProperty(body, "scale", Vector2.One, 0.1f);
        tw.TweenInterval(big ? 0.35f : 0.22f);
        tw.TweenProperty(body, "scale", new Vector2(1.25f, 1.08f), 0.3f).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.Out);
        tw.Parallel().TweenProperty(body, "modulate:a", 0f, 0.3f);

        var flash = Glow(holder, ShieldColor with { A = 0.7f }, big ? 3.2f : 1.6f);
        flash.Position = offset;
        var ft = flash.CreateTween();
        ft.TweenProperty(flash, "modulate:a", 0f, 0.25f);
    }

    // 气弹：从手里飞出一颗亮球，拖着尾巴打到目标炸开。curved 时先画一道虚线弹道再沿抛物线飞（计算弹道）。
    public static void KiBlast(Node2D layer, Vector2 from, Vector2 to, bool curved, Action onHit)
    {
        var aimDelay = curved ? 0.22f : 0f;
        var flight = curved ? 0.34f : 0.2f;
        var holder = Holder(layer, Vector2.Zero, 36, aimDelay + flight + 0.8f);
        var lift = curved ? -Mathf.Max(120f, from.DistanceTo(to) * 0.28f) : 0f;
        Vector2 At(float t)
        {
            var p = from.Lerp(to, t);
            return p + new Vector2(0f, lift * 4f * t * (1f - t));
        }

        if (curved)
        {
            for (var i = 0; i < 14; i++)
            {
                var t0 = i / 14f;
                var dash = new Line2D
                {
                    Points = [At(t0), At(t0 + 0.035f)],
                    Width = 3f,
                    DefaultColor = new Color(1f, 1f, 1f, 0f),
                };
                holder.AddChild(dash);
                var dt = dash.CreateTween();
                dt.TweenProperty(dash, "default_color:a", 0.75f, 0.06f).SetDelay(i * 0.012f);
                dt.TweenInterval(0.2f);
                dt.TweenProperty(dash, "default_color:a", 0f, 0.2f);
            }

            var mark = new Line2D { Points = Circle(to, 22f, 20), Width = 2.5f, DefaultColor = new Color(1f, 0.95f, 0.6f, 0.9f) };
            holder.AddChild(mark);
            var mt = mark.CreateTween();
            mt.TweenProperty(mark, "default_color:a", 0f, aimDelay + flight);
        }

        var ball = new Node2D { Scale = Vector2.Zero };
        holder.AddChild(ball);
        ball.GlobalPosition = from;
        Glow(ball, KiColor with { A = 0.9f }, 1.4f);
        Glow(ball, Colors.White, 0.55f);
        var trail = new Line2D
        {
            Width = 26f,
            WidthCurve = new Curve(),
            DefaultColor = KiColor with { A = 0.7f },
            Material = GohanFxKit.Additive(),
            BeginCapMode = Line2D.LineCapMode.Round,
        };
        trail.WidthCurve.AddPoint(new Vector2(0f, 0.15f));
        trail.WidthCurve.AddPoint(new Vector2(1f, 1f));
        holder.AddChild(trail);
        holder.MoveChild(trail, 0);

        var tw = ball.CreateTween();
        tw.TweenProperty(ball, "scale", Vector2.One, 0.08f).SetDelay(aimDelay);
        tw.TweenMethod(Callable.From<float>(t =>
        {
            ball.GlobalPosition = At(t);
            var pts = trail.Points;
            var list = new System.Collections.Generic.List<Vector2>(pts) { ball.GlobalPosition - holder.GlobalPosition };
            if (list.Count > 5)
            {
                list.RemoveAt(0);
            }

            trail.Points = list.ToArray();
        }), 0f, 1f, flight);
        tw.TweenCallback(Callable.From(() =>
        {
            ball.Visible = false;
            var fade = trail.CreateTween();
            fade.TweenProperty(trail, "modulate:a", 0f, 0.12f);
            Burst(layer, to, KiColor, 1f);
            onHit?.Invoke();
        }));
    }

    // 命中炸开：白闪 + 彩环 + 几根放射短线。
    public static void Burst(Node2D layer, Vector2 at, Color tint, float size)
    {
        var holder = Holder(layer, at, 37, 0.6f);
        var flash = Glow(holder, Colors.White, 0.5f * size);
        var ft = flash.CreateTween().SetParallel();
        ft.TweenProperty(flash, "scale", Vector2.One * 2.2f * size, 0.12f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        ft.TweenProperty(flash, "modulate:a", 0f, 0.2f).SetDelay(0.04f);
        var ring = new Sprite2D { Texture = GohanFxKit.Ring, Material = GohanFxKit.Additive(), Modulate = tint, Scale = Vector2.One * 0.3f * size };
        holder.AddChild(ring);
        var rt = ring.CreateTween().SetParallel();
        rt.TweenProperty(ring, "scale", Vector2.One * 2.4f * size, 0.25f).SetTrans(Tween.TransitionType.Expo).SetEase(Tween.EaseType.Out);
        rt.TweenProperty(ring, "modulate:a", 0f, 0.28f);
        for (var i = 0; i < 8; i++)
        {
            var a = i * Mathf.Tau / 8f + 0.2f;
            var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            var ray = new Line2D { Points = [dir * 20f * size, dir * 34f * size], Width = 4f * size, DefaultColor = Colors.White, Material = GohanFxKit.Additive() };
            holder.AddChild(ray);
            var t = ray.CreateTween().SetParallel();
            t.TweenProperty(ray, "position", dir * 46f * size, 0.18f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
            t.TweenProperty(ray, "modulate:a", 0f, 0.18f);
        }
    }

    // 扫腿：脚边一道月牙形风刃贴地横扫过去，扫到哪个敌人就在哪儿炸一下。
    public static void Sweep(Node2D layer, Vector2 foot, float facing, Vector2[] targets, Action onFirstHit)
    {
        var far = foot.X;
        foreach (var t in targets)
        {
            far = facing > 0 ? Mathf.Max(far, t.X) : Mathf.Min(far, t.X);
        }

        var distance = Mathf.Abs(far - foot.X) + 160f;
        const float duration = 0.36f;
        var holder = Holder(layer, foot, 34, duration + 0.6f);
        var blade = new Node2D { Position = new Vector2(-facing * 40f, -30f) };
        holder.AddChild(blade);
        // 三道两头收尖的弧线叠成风刃，外道最亮。
        for (var k = 0; k < 3; k++)
        {
            var arc = new Vector2[18];
            var rx = 150f - k * 22f;
            var ry = 60f - k * 9f;
            for (var i = 0; i < arc.Length; i++)
            {
                var a = Mathf.Lerp(-1.15f, 1.15f, i / (float)(arc.Length - 1));
                arc[i] = new Vector2(Mathf.Cos(a) * rx * facing - facing * k * 14f, Mathf.Sin(a) * ry);
            }

            var line = new Line2D
            {
                Points = arc,
                Width = 16f - k * 4f,
                WidthCurve = new Curve(),
                DefaultColor = k == 0 ? Colors.White : new Color(0.7f, 0.82f, 1f, 0.75f - k * 0.2f),
                Material = GohanFxKit.Additive(),
            };
            line.WidthCurve.AddPoint(new Vector2(0f, 0f));
            line.WidthCurve.AddPoint(new Vector2(0.5f, 1f));
            line.WidthCurve.AddPoint(new Vector2(1f, 0f));
            blade.AddChild(line);
        }

        var tw = blade.CreateTween().SetParallel();
        tw.TweenProperty(blade, "position:x", facing * distance, duration).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        tw.TweenProperty(blade, "scale", new Vector2(1.5f, 1.25f), duration);
        tw.Chain().TweenProperty(blade, "modulate:a", 0f, 0.12f);
        GohanFxKit.SpawnGroundDust(holder, Vector2.Zero, 10, 120f, new Color(0.8f, 0.78f, 0.72f), 0.5f);

        var first = true;
        foreach (var target in targets)
        {
            var reach = Mathf.Clamp(Mathf.Abs(target.X - foot.X) / distance, 0f, 1f);
            var hitAt = duration * Mathf.Sqrt(reach);
            layer.GetTree().CreateTimer(hitAt).Timeout += () =>
            {
                if (!GodotObject.IsInstanceValid(layer))
                {
                    return;
                }

                Burst(layer, target, new Color(0.8f, 0.9f, 1f), 0.8f);
                if (first)
                {
                    first = false;
                    onFirstHit?.Invoke();
                }
            };
        }
    }

    // 气合：身上扩出几圈扁平气浪横扫全场。
    public static void KiaiWave(Node2D layer, Vector2 bodyCenter, Color tint)
    {
        var holder = Holder(layer, bodyCenter, 32, 0.8f);
        for (var i = 0; i < 3; i++)
        {
            var ring = new Sprite2D { Texture = GohanFxKit.Ring, Material = GohanFxKit.Additive(), Modulate = tint with { A = 0.95f - i * 0.25f }, Scale = new Vector2(0.4f, 0.16f) };
            holder.AddChild(ring);
            var tw = ring.CreateTween().SetParallel();
            tw.TweenProperty(ring, "scale", new Vector2(13f - i * 2.5f, 4.2f - i * 0.8f), 0.45f + i * 0.08f)
                .SetDelay(i * 0.06f).SetTrans(Tween.TransitionType.Expo).SetEase(Tween.EaseType.Out);
            tw.TweenProperty(ring, "modulate:a", 0f, 0.42f).SetDelay(0.08f + i * 0.06f);
        }

        var flash = Glow(holder, Colors.White, 0.8f);
        var ft = flash.CreateTween().SetParallel();
        ft.TweenProperty(flash, "scale", Vector2.One * 3f, 0.16f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        ft.TweenProperty(flash, "modulate:a", 0f, 0.25f).SetDelay(0.04f);
    }

    // 冲撞残影：沿冲刺路线留下几张越来越淡的剪影，加几道速度线。
    public static void DashTrail(Node2D layer, Sprite2D model, Vector2 from, Vector2 to, Color tint)
    {
        var holder = Holder(layer, Vector2.Zero, model.ZIndex - 1, 0.7f);
        for (var i = 0; i < 4; i++)
        {
            var ghost = GohanFxKit.CopyLook(model);
            ghost.Material = GohanFxKit.Silhouette(tint, 1f);
            ghost.Modulate = new Color(1f, 1f, 1f, 0.5f - i * 0.1f);
            holder.AddChild(ghost);
            ghost.GlobalTransform = model.GlobalTransform;
            ghost.GlobalPosition = from.Lerp(to, i / 4f);
            var tw = ghost.CreateTween();
            tw.TweenProperty(ghost, "modulate:a", 0f, 0.3f).SetDelay(0.05f + i * 0.04f);
        }

        var dir = (to - from).Normalized();
        for (var i = 0; i < 6; i++)
        {
            var y = (i - 2.5f) * 26f;
            var start = from + dir.Orthogonal() * y;
            var line = new Line2D { Points = [start, start + dir * 120f], Width = 3f, DefaultColor = Colors.White with { A = 0.7f } };
            holder.AddChild(line);
            var tw = line.CreateTween().SetParallel();
            tw.TweenProperty(line, "position", dir * 160f, 0.25f).SetDelay(i * 0.02f);
            tw.TweenProperty(line, "modulate:a", 0f, 0.25f).SetDelay(i * 0.02f);
        }
    }

    private static Vector2[] Circle(Vector2 c, float r, int n)
    {
        var pts = new Vector2[n + 1];
        for (var i = 0; i <= n; i++)
        {
            var a = i * Mathf.Tau / n;
            pts[i] = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
        }

        return pts;
    }
}
