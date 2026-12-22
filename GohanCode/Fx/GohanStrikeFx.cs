using Godot;

namespace GohanMod.GohanCode.Fx;

public enum GohanStrikeTier
{
    Light,
    Heavy,
    Ki,
}

/// <summary>近战三档打击感 + 减益标记 + 害怕 + 能力牌落地光圈。只依赖 Godot，位置一律用全局坐标。</summary>
public static class GohanStrikeFx
{
    public static readonly Color KiGold = new(1f, 0.82f, 0.3f);
    private static readonly Color HeavyOrange = new(1f, 0.55f, 0.18f);
    private static readonly Color DebuffViolet = new(0.7f, 0.35f, 1f);
    private static readonly Color FearColor = new(0.45f, 0.58f, 0.85f);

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

    private static void Pop(Sprite2D s, Vector2 to, float grow, float fadeDelay, float fade)
    {
        var tw = s.CreateTween().SetParallel();
        tw.TweenProperty(s, "scale", to, grow).SetTrans(Tween.TransitionType.Expo).SetEase(Tween.EaseType.Out);
        tw.TweenProperty(s, "modulate:a", 0f, fade).SetDelay(fadeDelay);
    }

    private static void Rays(Node2D holder, int count, float inner, float outer, float travel, float width, Color color, float facing, float bias, float life)
    {
        for (var i = 0; i < count; i++)
        {
            var a = i * Mathf.Tau / count + GD.Randf() * 0.3f;
            var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            // 往出拳方向偏：顺着拳头那边的线更长。
            var len = 1f + bias * Mathf.Max(0f, dir.X * facing);
            var ray = Spike(dir * inner, dir * outer * len, width, color);
            holder.AddChild(ray);
            var tw = ray.CreateTween().SetParallel();
            tw.TweenProperty(ray, "position", dir * travel * len, life).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
            tw.TweenProperty(ray, "modulate:a", 0f, life);
        }
    }

    // 尖刺：粗端在 from，往 to 收成一个尖。Line2D 的宽度曲线在这里会塌成 1 像素，所以用多边形。
    private static Polygon2D Spike(Vector2 from, Vector2 to, float width, Color color)
    {
        var side = (to - from).Normalized().Orthogonal() * width * 0.5f;
        return new Polygon2D { Polygon = [from + side, to, from - side], Color = color, Material = GohanFxKit.Additive() };
    }

    public static void Impact(Node2D layer, Vector2 at, Vector2 foot, float facing, GohanStrikeTier tier)
    {
        switch (tier)
        {
            case GohanStrikeTier.Heavy:
                Heavy(layer, at, foot, facing);
                break;
            case GohanStrikeTier.Ki:
                KiFist(layer, at, facing);
                break;
            default:
                Light(layer, at, facing);
                break;
        }
    }

    // 轻拳：一记白色小星闪，几根顺着拳路的短线，干脆利落。
    private static void Light(Node2D layer, Vector2 at, float facing)
    {
        var holder = Holder(layer, at + new Vector2(-facing * 20f, 0f), 36, 0.4f);
        Pop(Glow(holder, GohanFxKit.SoftDot, Colors.White, Vector2.One * 0.4f), Vector2.One * 1.5f, 0.08f, 0.03f, 0.14f);
        var star = new Polygon2D { Polygon = Star(4, 46f, 9f), Color = new Color(1f, 0.97f, 0.85f), Material = GohanFxKit.Additive(), Rotation = 0.3f, Scale = Vector2.One * 0.4f };
        holder.AddChild(star);
        var st = star.CreateTween().SetParallel();
        st.TweenProperty(star, "scale", Vector2.One * 1.1f, 0.07f).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        st.TweenProperty(star, "modulate:a", 0f, 0.12f).SetDelay(0.06f);
        Pop(Glow(holder, GohanFxKit.Ring, new Color(1f, 0.95f, 0.75f, 0.8f), Vector2.One * 0.25f), Vector2.One * 1.2f, 0.16f, 0f, 0.18f);
        Rays(holder, 6, 16f, 40f, 30f, 6f, Colors.White, facing, 0.9f, 0.14f);
    }

    // 重拳：橙白大闪 + 两层冲击环 + 横向压扁的气压盘，敌人脚下扬尘碎石。
    private static void Heavy(Node2D layer, Vector2 at, Vector2 foot, float facing)
    {
        var holder = Holder(layer, at, 37, 0.9f);
        Pop(Glow(holder, GohanFxKit.SoftDot, Colors.White, Vector2.One * 0.6f), Vector2.One * 2.4f, 0.1f, 0.05f, 0.22f);
        Pop(Glow(holder, GohanFxKit.SoftDot, HeavyOrange with { A = 0.9f }, Vector2.One * 0.8f), Vector2.One * 2f, 0.16f, 0.08f, 0.3f);
        var star = new Polygon2D { Polygon = Star(6, 70f, 14f), Color = new Color(1f, 0.92f, 0.7f), Material = GohanFxKit.Additive(), Scale = Vector2.One * 0.3f, Rotation = GD.Randf() };
        holder.AddChild(star);
        var st = star.CreateTween().SetParallel();
        st.TweenProperty(star, "scale", Vector2.One * 1.5f, 0.09f).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        st.TweenProperty(star, "modulate:a", 0f, 0.16f).SetDelay(0.08f);
        Pop(Glow(holder, GohanFxKit.Ring, HeavyOrange, Vector2.One * 0.3f), Vector2.One * 2.1f, 0.3f, 0.02f, 0.34f);
        var late = Glow(holder, GohanFxKit.Ring, Colors.White with { A = 0f }, Vector2.One * 0.3f);
        var lt = late.CreateTween().SetParallel();
        lt.TweenProperty(late, "modulate:a", 0.8f, 0.01f).SetDelay(0.07f);
        lt.TweenProperty(late, "scale", Vector2.One * 2.8f, 0.32f).SetDelay(0.07f).SetTrans(Tween.TransitionType.Expo).SetEase(Tween.EaseType.Out);
        lt.TweenProperty(late, "modulate:a", 0f, 0.3f).SetDelay(0.1f);
        Pop(Glow(holder, GohanFxKit.Ring, new Color(1f, 0.8f, 0.55f, 0.7f), new Vector2(0.4f, 0.12f)), new Vector2(4.6f, 1.1f), 0.35f, 0.05f, 0.35f);
        Rays(holder, 12, 34f, 80f, 60f, 9f, new Color(1f, 0.95f, 0.85f), facing, 1.2f, 0.22f);

        var ground = Holder(layer, Vector2.Zero, 30, 1.2f);
        GohanFxKit.SpawnGroundDust(ground, foot, 10, 170f, new Color(0.75f, 0.68f, 0.6f, 0.5f), 0.7f);
        GohanFxKit.SpawnDebris(ground, foot, 8, 70f, 120f, 0.6f, 0.05f);
        GohanFxKit.SpawnGroundRing(ground, foot, new Color(1f, 0.85f, 0.6f, 0.6f), 210f, 0.35f);
    }

    // 气劲拳：拳头上的气在身体里炸开——金色气团膨胀，三圈气环错开扩散，火星顺着拳路喷出去，余气往上飘。
    private static void KiFist(Node2D layer, Vector2 at, float facing)
    {
        var holder = Holder(layer, at, 37, 1.1f);
        Pop(Glow(holder, GohanFxKit.SoftDot, Colors.White, Vector2.One * 0.5f), Vector2.One * 2.4f, 0.09f, 0.04f, 0.18f);
        var orb = Glow(holder, GohanFxKit.SoftDot, KiGold with { A = 0.95f }, Vector2.One * 0.6f);
        var ot = orb.CreateTween();
        ot.TweenProperty(orb, "scale", Vector2.One * 3f, 0.18f).SetTrans(Tween.TransitionType.Expo).SetEase(Tween.EaseType.Out);
        ot.TweenProperty(orb, "modulate:a", 0f, 0.3f);
        for (var i = 0; i < 3; i++)
        {
            var ring = Glow(holder, GohanFxKit.Ring, KiGold with { A = 0f }, Vector2.One * 0.3f);
            var rt = ring.CreateTween().SetParallel();
            rt.TweenProperty(ring, "modulate:a", 0.9f - i * 0.2f, 0.01f).SetDelay(i * 0.07f);
            rt.TweenProperty(ring, "scale", Vector2.One * (3.4f - i * 0.5f), 0.36f).SetDelay(i * 0.07f).SetTrans(Tween.TransitionType.Expo).SetEase(Tween.EaseType.Out);
            rt.TweenProperty(ring, "modulate:a", 0f, 0.3f).SetDelay(0.06f + i * 0.07f);
        }

        // 火星：往出拳方向的锥形里喷，带一小截拖尾。
        for (var i = 0; i < 16; i++)
        {
            var a = (GD.Randf() * 2f - 1f) * 0.9f;
            var dir = new Vector2(Mathf.Cos(a) * facing, Mathf.Sin(a));
            var dist = Mathf.Lerp(90f, 220f, GD.Randf());
            var spark = Spike(dir * 6f, -dir * 22f, 5f, new Color(1f, 0.93f, 0.6f));
            holder.AddChild(spark);
            var t = spark.CreateTween().SetParallel();
            t.TweenProperty(spark, "position", dir * dist, 0.32f).SetTrans(Tween.TransitionType.Quart).SetEase(Tween.EaseType.Out);
            t.TweenProperty(spark, "modulate:a", 0f, 0.2f).SetDelay(0.14f);
        }

        for (var i = 0; i < 8; i++)
        {
            var mote = Glow(holder, GohanFxKit.SoftDot, KiGold with { A = 0f }, Vector2.One * Mathf.Lerp(0.08f, 0.16f, GD.Randf()));
            mote.Position = new Vector2((GD.Randf() * 2f - 1f) * 60f, (GD.Randf() * 2f - 1f) * 40f);
            var delay = 0.1f + GD.Randf() * 0.2f;
            var t = mote.CreateTween().SetParallel();
            t.TweenProperty(mote, "modulate:a", 0.9f, 0.08f).SetDelay(delay);
            t.TweenProperty(mote, "position", mote.Position + new Vector2(0f, -Mathf.Lerp(50f, 110f, GD.Randf())), 0.6f).SetDelay(delay).SetEase(Tween.EaseType.Out);
            t.TweenProperty(mote, "modulate:a", 0f, 0.3f).SetDelay(delay + 0.35f);
        }
    }

    // 普通减益：三道紫色下压箭头砸到敌人头顶，身上一圈暗色往里收。
    public static void DebuffMark(Node2D layer, Vector2 at, float height)
    {
        var holder = Holder(layer, at, 38, 1f);
        var top = new Vector2(0f, -height * 0.5f);
        for (var i = 0; i < 3; i++)
        {
            var chevron = new Line2D
            {
                Points = [new(-26f, -12f), new(0f, 12f), new(26f, -12f)],
                Width = 7f,
                DefaultColor = DebuffViolet with { A = 0f },
                Material = GohanFxKit.Additive(),
                JointMode = Line2D.LineJointMode.Round,
                BeginCapMode = Line2D.LineCapMode.Round,
                EndCapMode = Line2D.LineCapMode.Round,
                Position = top + new Vector2(0f, -110f - i * 30f),
            };
            holder.AddChild(chevron);
            var t = chevron.CreateTween().SetParallel();
            t.TweenProperty(chevron, "default_color:a", 1f, 0.08f).SetDelay(i * 0.06f);
            t.TweenProperty(chevron, "position", top + new Vector2(0f, -10f - i * 22f), 0.26f).SetDelay(i * 0.06f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
            t.TweenProperty(chevron, "default_color:a", 0f, 0.25f).SetDelay(0.32f + i * 0.06f);
        }

        var ring = Glow(holder, GohanFxKit.Ring, DebuffViolet with { A = 0f }, Vector2.One * 3.2f);
        var rt = ring.CreateTween().SetParallel();
        rt.TweenProperty(ring, "modulate:a", 0.8f, 0.1f).SetDelay(0.22f);
        rt.TweenProperty(ring, "scale", Vector2.One * 0.8f, 0.4f).SetDelay(0.22f).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.In);
        rt.TweenProperty(ring, "modulate:a", 0f, 0.2f).SetDelay(0.5f);
    }

    // 害怕：蓝灰色的影子从身上分出来发抖，额头冒两滴冷汗。
    public static void FearShiver(Node2D layer, Sprite2D model, Vector2 head)
    {
        var holder = Holder(layer, Vector2.Zero, model.ZIndex + 1, 0.9f);
        for (var i = 0; i < 2; i++)
        {
            var ghost = GohanFxKit.CopyLook(model);
            ghost.Material = GohanFxKit.Silhouette(FearColor, 1f);
            ghost.Modulate = new Color(1f, 1f, 1f, 0.38f);
            holder.AddChild(ghost);
            ghost.GlobalTransform = model.GlobalTransform;
            var basePos = model.GlobalPosition;
            ghost.GlobalPosition = basePos;
            var side = i == 0 ? 1f : -1f;
            var t = ghost.CreateTween();
            for (var k = 0; k < 6; k++)
            {
                t.TweenProperty(ghost, "global_position", basePos + new Vector2(side * (k % 2 == 0 ? 12f : 4f), 0f), 0.05f);
            }

            t.TweenProperty(ghost, "modulate:a", 0f, 0.25f);
        }

        for (var i = 0; i < 2; i++)
        {
            var drop = new Polygon2D
            {
                Polygon = [new(0f, -11f), new(6f, 2f), new(4f, 8f), new(0f, 10f), new(-4f, 8f), new(-6f, 2f)],
                Color = new Color(0.7f, 0.85f, 1f, 0f),
                Position = head + new Vector2(i == 0 ? -34f : 30f, -6f + i * 10f),
            };
            holder.AddChild(drop);
            var t = drop.CreateTween().SetParallel();
            t.TweenProperty(drop, "color:a", 0.95f, 0.08f).SetDelay(0.05f + i * 0.12f);
            t.TweenProperty(drop, "position", drop.Position + new Vector2(0f, 36f), 0.5f).SetDelay(0.05f + i * 0.12f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
            t.TweenProperty(drop, "color:a", 0f, 0.15f).SetDelay(0.42f + i * 0.12f);
        }
    }

    // 消耗害怕：胸口一层蓝灰色碎片崩开，中间亮一下。
    public static void FearShatter(Node2D layer, Vector2 chest)
    {
        var holder = Holder(layer, chest, 36, 0.8f);
        Pop(Glow(holder, GohanFxKit.SoftDot, new Color(0.85f, 0.92f, 1f), Vector2.One * 0.4f), Vector2.One * 1.9f, 0.1f, 0.03f, 0.2f);
        Pop(Glow(holder, GohanFxKit.Ring, FearColor, Vector2.One * 0.3f), Vector2.One * 2.2f, 0.28f, 0f, 0.3f);
        for (var i = 0; i < 16; i++)
        {
            var a = i * Mathf.Tau / 16f + GD.Randf() * 0.4f;
            var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            var s = Mathf.Lerp(12f, 22f, GD.Randf());
            var shard = new Polygon2D
            {
                Polygon = [new(-s * 0.5f, -s * 0.3f), new(s, 0f), new(-s * 0.4f, s * 0.5f)],
                Color = new Color(0.32f, 0.38f, 0.55f, 0.95f),
                Rotation = a,
                Position = dir * 14f,
            };
            holder.AddChild(shard);
            var dist = Mathf.Lerp(70f, 130f, GD.Randf());
            var t = shard.CreateTween().SetParallel();
            t.TweenProperty(shard, "position", dir * dist + new Vector2(0f, 30f), 0.5f).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
            t.TweenProperty(shard, "rotation", a + (GD.Randf() * 2f - 1f) * 3f, 0.5f);
            t.TweenProperty(shard, "color:a", 0f, 0.25f).SetDelay(0.28f);
        }
    }

    // 能力牌：脚下两圈光环铺开，一道柔光柱升起，光点顺着光柱往上飘。颜色按路线。
    public static void PowerRing(Node2D layer, Vector2 foot, float height, Color tint)
    {
        var holder = Holder(layer, foot, 22, 1.3f);
        GohanFxKit.SpawnGroundRing(holder, Vector2.Zero, tint with { A = 0.9f }, 230f, 0.5f);
        var second = new Node2D();
        holder.AddChild(second);
        holder.GetTree().CreateTimer(0.12f).Timeout += () =>
        {
            if (GodotObject.IsInstanceValid(second))
            {
                GohanFxKit.SpawnGroundRing(second, Vector2.Zero, Colors.White with { A = 0.6f }, 170f, 0.45f);
            }
        };
        var pillar = Glow(holder, GohanFxKit.SoftDot, tint with { A = 0f }, new Vector2(1.6f, 0.4f));
        pillar.Position = new Vector2(0f, -height * 0.4f);
        var pt = pillar.CreateTween().SetParallel();
        pt.TweenProperty(pillar, "modulate:a", 0.5f, 0.12f);
        pt.TweenProperty(pillar, "scale", new Vector2(1.1f, height / 40f), 0.35f).SetTrans(Tween.TransitionType.Expo).SetEase(Tween.EaseType.Out);
        pt.TweenProperty(pillar, "modulate:a", 0f, 0.5f).SetDelay(0.3f);
        for (var i = 0; i < 14; i++)
        {
            var mote = Glow(holder, GohanFxKit.SoftDot, Colors.White with { A = 0f }, Vector2.One * Mathf.Lerp(0.07f, 0.14f, GD.Randf()));
            var a = GD.Randf() * Mathf.Tau;
            mote.Position = new Vector2(Mathf.Cos(a) * 90f, Mathf.Sin(a) * 22f);
            mote.Modulate = tint.Lerp(Colors.White, 0.5f) with { A = 0f };
            var delay = GD.Randf() * 0.3f;
            var t = mote.CreateTween().SetParallel();
            t.TweenProperty(mote, "modulate:a", 1f, 0.1f).SetDelay(delay);
            t.TweenProperty(mote, "position", new Vector2(mote.Position.X * 0.5f, -height * Mathf.Lerp(0.5f, 0.95f, GD.Randf())), 0.8f).SetDelay(delay).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.Out);
            t.TweenProperty(mote, "modulate:a", 0f, 0.3f).SetDelay(delay + 0.5f);
        }
    }

    private static Vector2[] Star(int points, float outer, float inner)
    {
        var pts = new Vector2[points * 2];
        for (var i = 0; i < pts.Length; i++)
        {
            var a = i * Mathf.Pi / points;
            pts[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (i % 2 == 0 ? outer : inner);
        }

        return pts;
    }

    private static Vector2[] Circle(float r, int n)
    {
        var pts = new Vector2[n + 1];
        for (var i = 0; i <= n; i++)
        {
            var a = i * Mathf.Tau / n;
            pts[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
        }

        return pts;
    }
}
