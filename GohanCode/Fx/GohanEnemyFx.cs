using Godot;

namespace GohanMod.GohanCode.Fx;

/// <summary>龙珠敌人（布欧、沙鲁 Max、达普拉、小沙鲁）的动作和特效。只依赖 Godot，坐标一律全局；离线预览直接编译这份。</summary>
public static class GohanEnemyFx
{
    public static readonly Color BuuPink = new(1f, 0.45f, 0.75f);
    public static readonly Color CellViolet = new(0.78f, 0.35f, 1f);
    public static readonly Color DaburaRed = new(0.95f, 0.18f, 0.12f);
    public static readonly Color KiBlue = new(0.45f, 0.8f, 1f);
    private static readonly Color StoneGray = new(0.62f, 0.6f, 0.56f);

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

    private static Sprite2D Glow(Node parent, Color tint, Vector2 pos, float scale)
    {
        var s = new Sprite2D { Texture = GohanFxKit.SoftDot, Material = GohanFxKit.Additive(), Modulate = tint, Position = pos, Scale = Vector2.One * scale };
        parent.AddChild(s);
        return s;
    }

    private static bool Alive(GodotObject o) => GodotObject.IsInstanceValid(o);

    // ---------- 身体动作 ----------

    public static Vector2 Rest(Sprite2D s) => s.HasMeta("gh_rest") ? s.GetMeta("gh_rest").AsVector2() : s.Position;
    private static Vector2 RestScale(Sprite2D s) => s.HasMeta("gh_scale") ? s.GetMeta("gh_scale").AsVector2() : s.Scale;

    /// <summary>待机呼吸：轻微的上下和胖瘦起伏。phase 让同场几只错开。</summary>
    public static Tween Breathe(Sprite2D s, float amount = 1f, float phase = 0f)
    {
        if (s.HasMeta("gh_rest"))
        {
            return null;
        }

        s.SetMeta("gh_rest", s.Position);
        s.SetMeta("gh_scale", s.Scale);
        var scale = s.Scale;
        var tw = s.CreateTween().SetLoops();
        tw.TweenInterval(phase);
        tw.TweenProperty(s, "scale", new Vector2(scale.X * (1f + 0.012f * amount), scale.Y * (1f - 0.02f * amount)), 0.7f).SetTrans(Tween.TransitionType.Sine);
        tw.TweenProperty(s, "scale", scale, 0.7f).SetTrans(Tween.TransitionType.Sine);
        return tw;
    }

    /// <summary>出招前冲：向左冲一段停住再回原位。</summary>
    public static void Lunge(Sprite2D s, float distance = 90f, float hold = 0.14f)
    {
        var rest = Rest(s);
        var tw = s.CreateTween();
        tw.TweenProperty(s, "position", rest + new Vector2(-distance, -distance * 0.12f), 0.1f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        tw.TweenInterval(hold);
        tw.TweenProperty(s, "position", rest, 0.24f).SetTrans(Tween.TransitionType.Quad);
    }

    /// <summary>冲到目标跟前、停一下、跳回来（小沙鲁连环踢）。</summary>
    public static void DashTo(Sprite2D s, Vector2 targetGlobal, float hold)
    {
        var rest = Rest(s);
        var parent = s.GetParent<Node2D>();
        var to = parent.ToLocal(targetGlobal + new Vector2(120f, 0f));
        var tw = s.CreateTween();
        tw.TweenProperty(s, "position", to, 0.13f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        tw.TweenInterval(hold);
        tw.TweenMethod(Callable.From<float>(t =>
        {
            if (Alive(s))
            {
                s.Position = to.Lerp(rest, t) + new Vector2(0f, -120f * 4f * t * (1f - t));
            }
        }), 0f, 1f, 0.3f);
    }

    /// <summary>受击：闪白、往后一顿。</summary>
    public static void Hurt(Sprite2D s)
    {
        var rest = Rest(s);
        var tw = s.CreateTween();
        tw.TweenProperty(s, "self_modulate", new Color(2.6f, 2.6f, 2.6f), 0.03f);
        tw.Parallel().TweenProperty(s, "position", rest + new Vector2(16f, 0f), 0.04f);
        tw.TweenProperty(s, "self_modulate", Colors.White, 0.14f);
        tw.Parallel().TweenProperty(s, "position", rest, 0.14f);
    }

    /// <summary>肚皮弹弹：先压扁蓄力，再弹起前顶，落地回弹。</summary>
    public static void BellyBounce(Sprite2D s)
    {
        var rest = Rest(s);
        var sc = RestScale(s);
        var tw = s.CreateTween();
        tw.TweenProperty(s, "scale", new Vector2(sc.X * 1.14f, sc.Y * 0.84f), 0.12f).SetTrans(Tween.TransitionType.Quad);
        tw.Parallel().TweenProperty(s, "position", rest + new Vector2(0f, 30f), 0.12f);
        tw.TweenProperty(s, "scale", new Vector2(sc.X * 0.9f, sc.Y * 1.12f), 0.1f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        tw.Parallel().TweenProperty(s, "position", rest + new Vector2(-150f, -70f), 0.12f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        tw.TweenProperty(s, "scale", new Vector2(sc.X * 1.1f, sc.Y * 0.9f), 0.08f);
        tw.Parallel().TweenProperty(s, "position", rest + new Vector2(-110f, 0f), 0.1f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        tw.TweenProperty(s, "scale", sc, 0.3f).SetTrans(Tween.TransitionType.Elastic).SetEase(Tween.EaseType.Out);
        tw.Parallel().TweenProperty(s, "position", rest, 0.3f).SetTrans(Tween.TransitionType.Quad);
    }

    /// <summary>原地快速左右抖（连打、发怒）。</summary>
    public static void Jitter(Sprite2D s, float seconds, float amplitude = 8f)
    {
        var rest = Rest(s);
        var tw = s.CreateTween();
        var steps = Mathf.Max(2, (int)(seconds / 0.05f));
        for (var i = 0; i < steps; i++)
        {
            tw.TweenProperty(s, "position", rest + new Vector2((i % 2 == 0 ? -1f : 1f) * amplitude, Rand(-2f, 2f)), 0.05f);
        }

        tw.TweenProperty(s, "position", rest, 0.06f);
    }

    /// <summary>被打断：后仰踉跄两下。</summary>
    public static void Stagger(Sprite2D s)
    {
        var rest = Rest(s);
        var tw = s.CreateTween();
        tw.TweenProperty(s, "rotation", 0.12f, 0.16f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        tw.Parallel().TweenProperty(s, "position", rest + new Vector2(40f, 10f), 0.16f);
        tw.TweenProperty(s, "rotation", -0.06f, 0.22f).SetTrans(Tween.TransitionType.Sine);
        tw.TweenProperty(s, "rotation", 0.04f, 0.22f).SetTrans(Tween.TransitionType.Sine);
        tw.TweenProperty(s, "rotation", 0f, 0.25f).SetTrans(Tween.TransitionType.Sine);
        tw.Parallel().TweenProperty(s, "position", rest, 0.4f);
    }

    /// <summary>巨大身体的抬脚/下砸：先抬高再重重压下。</summary>
    public static void HeavyDrop(Sprite2D s, float lift, float squash)
    {
        var rest = Rest(s);
        var sc = RestScale(s);
        var tw = s.CreateTween();
        tw.TweenProperty(s, "position", rest + new Vector2(0f, -lift), 0.22f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        tw.TweenInterval(0.08f);
        tw.TweenProperty(s, "position", rest + new Vector2(0f, 12f), 0.08f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        tw.Parallel().TweenProperty(s, "scale", new Vector2(sc.X * (1f + squash), sc.Y * (1f - squash)), 0.08f);
        tw.TweenProperty(s, "position", rest, 0.3f).SetTrans(Tween.TransitionType.Elastic).SetEase(Tween.EaseType.Out);
        tw.Parallel().TweenProperty(s, "scale", sc, 0.3f).SetTrans(Tween.TransitionType.Elastic).SetEase(Tween.EaseType.Out);
    }

    // ---------- 特效 ----------

    /// <summary>立绘剪影闪一下（变身白闪、变强红闪）。</summary>
    public static void FlashSilhouette(Node2D layer, Sprite2D s, Color tint, float life, float grow = 1.06f)
    {
        var ghost = GohanFxKit.CopyLook(s);
        ghost.Material = GohanFxKit.Silhouette(tint, 1f);
        ghost.ZIndex = s.ZIndex + 1;
        layer.AddChild(ghost);
        ghost.GlobalTransform = s.GlobalTransform;
        var to = ghost.Scale * grow;
        var tw = ghost.CreateTween().SetParallel();
        tw.TweenProperty(ghost, "scale", to, life).SetTrans(Tween.TransitionType.Expo).SetEase(Tween.EaseType.Out);
        tw.TweenProperty(ghost, "modulate:a", 0f, life);
        GohanFxKit.FreeLater(ghost, life + 0.05f);
    }

    /// <summary>气焰：剪影在身后一圈圈往上飘（魔王之力、布欧发怒）。</summary>
    public static void Aura(Node2D layer, Sprite2D s, Color tint, float seconds)
    {
        var count = Mathf.Max(4, (int)(seconds / 0.08f));
        for (var i = 0; i < count; i++)
        {
            var delay = i * 0.08f;
            layer.GetTree().CreateTimer(delay).Timeout += () =>
            {
                if (!Alive(s) || !Alive(layer))
                {
                    return;
                }

                var ghost = GohanFxKit.CopyLook(s);
                ghost.Material = GohanFxKit.Silhouette(tint, 0.85f);
                ghost.ZIndex = s.ZIndex - 1;
                layer.AddChild(ghost);
                ghost.GlobalTransform = s.GlobalTransform;
                var tw = ghost.CreateTween().SetParallel();
                tw.TweenProperty(ghost, "scale", ghost.Scale * new Vector2(1.14f, 1.22f), 0.5f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
                tw.TweenProperty(ghost, "position", ghost.Position + new Vector2(0f, -48f), 0.5f);
                tw.TweenProperty(ghost, "modulate:a", 0f, 0.5f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
                GohanFxKit.FreeLater(ghost, 0.5f);
            };
        }
    }

    /// <summary>持续脉动的光（沙鲁 Max 蓄力、弱点露出）。返回节点，结束时调 StopPulse。</summary>
    public static Node2D Pulse(Sprite2D s, Color tint, float size, float period)
    {
        var holder = new Node2D { Name = "GhPulse" };
        s.AddChild(holder);
        holder.Position = s.GetRect().GetCenter();
        var local = size / Mathf.Max(0.01f, s.GlobalScale.X) / 128f;
        var glow = Glow(holder, tint with { A = 0.55f }, Vector2.Zero, local);
        var core = Glow(holder, Colors.White with { A = 0.25f }, Vector2.Zero, local * 0.4f);
        foreach (var g in new[] { glow, core })
        {
            var tw = g.CreateTween().SetLoops();
            tw.TweenProperty(g, "scale", g.Scale * 1.18f, period / 2f).SetTrans(Tween.TransitionType.Sine);
            tw.TweenProperty(g, "scale", g.Scale, period / 2f).SetTrans(Tween.TransitionType.Sine);
        }

        holder.Modulate = Colors.Transparent;
        holder.CreateTween().TweenProperty(holder, "modulate", Colors.White, 0.25f);
        return holder;
    }

    public static void StopPulse(Sprite2D s)
    {
        foreach (var child in s.GetChildren())
        {
            if (child is Node2D { Name: var name } n && name.ToString().StartsWith("GhPulse"))
            {
                var tw = n.CreateTween();
                tw.TweenProperty(n, "modulate:a", 0f, 0.2f);
                tw.TweenCallback(Callable.From(n.QueueFree));
            }
        }
    }

    /// <summary>气弹：从 from 飞到 to，命中处炸一团光。arc 为抛物线高度。</summary>
    public static void Projectile(Node2D layer, Vector2 from, Vector2 to, Color tint, float size, float fly, float delay = 0f, float arc = 0f)
    {
        var holder = Holder(layer, from, 30, delay + fly + 0.6f);
        var orb = Glow(holder, tint, Vector2.Zero, size / 128f);
        var core = Glow(orb, Colors.White, Vector2.Zero, 0.45f);
        orb.Modulate = tint with { A = 0f };
        var delta = to - from;
        var tw = orb.CreateTween();
        tw.TweenInterval(delay);
        tw.TweenProperty(orb, "modulate:a", 1f, 0.03f);
        tw.TweenMethod(Callable.From<float>(t => orb.Position = delta * t + new Vector2(0f, -arc * 4f * t * (1f - t))), 0f, 1f, fly)
            .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        tw.TweenProperty(orb, "modulate:a", 0f, 0.02f);

        // 拖尾：几颗淡点跟着跑。
        for (var i = 1; i <= 3; i++)
        {
            var tail = Glow(holder, tint with { A = 0f }, Vector2.Zero, size / 128f * (1f - i * 0.2f));
            var lag = i * 0.03f;
            var tt = tail.CreateTween();
            tt.TweenInterval(delay + lag);
            tt.TweenProperty(tail, "modulate:a", 0.45f - i * 0.1f, 0.02f);
            tt.TweenMethod(Callable.From<float>(t => tail.Position = delta * t + new Vector2(0f, -arc * 4f * t * (1f - t))), 0f, 1f, fly)
                .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
            tt.TweenProperty(tail, "modulate:a", 0f, 0.02f);
        }

        layer.GetTree().CreateTimer(delay + fly).Timeout += () =>
        {
            if (Alive(layer))
            {
                Burst(layer, to, tint, size * 1.6f);
            }
        };
    }

    /// <summary>一团光爆：亮核 + 外环 + 四散的光点。</summary>
    public static void Burst(Node2D layer, Vector2 at, Color tint, float size)
    {
        var holder = Holder(layer, at, 31, 0.7f);
        var flash = Glow(holder, Colors.White, Vector2.Zero, size / 128f * 0.6f);
        var glow = Glow(holder, tint, Vector2.Zero, size / 128f * 0.5f);
        var ring = new Sprite2D { Texture = GohanFxKit.Ring, Material = GohanFxKit.Additive(), Modulate = tint, Scale = Vector2.One * size / 128f * 0.4f };
        holder.AddChild(ring);
        Pop(flash, flash.Scale * 1.6f, 0.08f, 0f, 0.18f);
        Pop(glow, glow.Scale * 2.2f, 0.2f, 0.05f, 0.35f);
        Pop(ring, ring.Scale * 3f, 0.3f, 0f, 0.3f);
        for (var i = 0; i < 8; i++)
        {
            var a = i * Mathf.Tau / 8f + Rand(-0.3f, 0.3f);
            var spark = Glow(holder, tint, Vector2.Zero, size / 128f * 0.18f);
            var tw = spark.CreateTween().SetParallel();
            tw.TweenProperty(spark, "position", new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * size * Rand(0.6f, 1.1f), 0.35f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
            tw.TweenProperty(spark, "modulate:a", 0f, 0.35f);
        }
    }

    private static void Pop(Sprite2D s, Vector2 to, float grow, float fadeDelay, float fade)
    {
        var tw = s.CreateTween().SetParallel();
        tw.TweenProperty(s, "scale", to, grow).SetTrans(Tween.TransitionType.Expo).SetEase(Tween.EaseType.Out);
        tw.TweenProperty(s, "modulate:a", 0f, fade).SetDelay(fadeDelay);
    }

    /// <summary>拳影：一只淡色拳形光点从身前戳向目标。</summary>
    public static void PunchStreak(Node2D layer, Vector2 from, Vector2 to, Color tint, float delay)
    {
        var holder = Holder(layer, from, 29, delay + 0.4f);
        var dir = (to - from).Normalized();
        var streak = new Polygon2D
        {
            Polygon = [new Vector2(0f, -30f), new Vector2(150f, -12f), new Vector2(180f, 0f), new Vector2(150f, 12f), new Vector2(0f, 30f)],
            Color = tint with { A = 0f },
            Material = GohanFxKit.Additive(),
            Rotation = dir.Angle(),
        };
        streak.AddChild(new Polygon2D
        {
            Polygon = [new Vector2(40f, -8f), new Vector2(160f, -3f), new Vector2(172f, 0f), new Vector2(160f, 3f), new Vector2(40f, 8f)],
            Color = Colors.White with { A = 0.9f },
            Material = GohanFxKit.Additive(),
        });
        holder.AddChild(streak);
        var tw = streak.CreateTween();
        tw.TweenInterval(delay);
        tw.TweenProperty(streak, "color:a", 1f, 0.02f);
        tw.Parallel().TweenProperty(streak, "position", (to - from) * 0.85f, 0.09f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        tw.TweenProperty(streak, "color:a", 0f, 0.1f);
        layer.GetTree().CreateTimer(delay + 0.09f).Timeout += () =>
        {
            if (Alive(layer))
            {
                Burst(layer, to + new Vector2(Rand(-30f, 30f), Rand(-40f, 40f)), tint, 120f);
            }
        };
    }

    /// <summary>蒸汽：从几个气孔喷白烟往上散（胖布欧发怒）。</summary>
    public static void Steam(Node2D layer, Vector2[] vents, float seconds)
    {
        var count = Mathf.Max(4, (int)(seconds / 0.06f));
        for (var i = 0; i < count; i++)
        {
            var vent = vents[i % vents.Length];
            var delay = i * 0.06f;
            layer.GetTree().CreateTimer(delay).Timeout += () =>
            {
                if (!Alive(layer))
                {
                    return;
                }

                var holder = Holder(layer, vent, 32, 1f);
                var puff = new Sprite2D { Texture = GohanFxKit.SoftDot, Modulate = new Color(1f, 1f, 1f, 0.85f), Scale = Vector2.One * Rand(0.28f, 0.4f) };
                holder.AddChild(puff);
                var tw = puff.CreateTween().SetParallel();
                tw.TweenProperty(puff, "position", new Vector2(Rand(-40f, 40f), -Rand(110f, 170f)), 0.8f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
                tw.TweenProperty(puff, "scale", puff.Scale * 2.4f, 0.8f);
                tw.TweenProperty(puff, "modulate:a", 0f, 0.8f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
            };
        }
    }

    /// <summary>一大团烟爆开（布欧变身、变糖处）。</summary>
    public static void SmokeBurst(Node2D layer, Vector2 center, Color tint, float radius, int count)
    {
        var holder = Holder(layer, center, 33, 1.4f);
        for (var i = 0; i < count; i++)
        {
            var a = i * Mathf.Tau / count + Rand(-0.25f, 0.25f);
            var puff = new Sprite2D { Texture = GohanFxKit.SoftDot, Modulate = tint with { A = 0.72f }, Scale = Vector2.One * radius / 128f * Rand(0.45f, 0.7f) };
            holder.AddChild(puff);
            var to = new Vector2(Mathf.Cos(a), Mathf.Sin(a) * 0.75f) * radius * Rand(0.6f, 1.1f);
            var tw = puff.CreateTween().SetParallel();
            tw.TweenProperty(puff, "position", to, 0.9f).SetTrans(Tween.TransitionType.Expo).SetEase(Tween.EaseType.Out);
            tw.TweenProperty(puff, "scale", puff.Scale * 1.8f, 1.1f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
            tw.TweenProperty(puff, "modulate:a", 0f, 0.7f).SetDelay(0.45f);
        }
    }

    /// <summary>细光线：从 from 拉到 to 一闪（布欧触角的变糖光线）。</summary>
    public static void Zap(Node2D layer, Vector2 from, Vector2 to, Color tint, float width, float delay = 0f)
    {
        var holder = Holder(layer, from, 34, delay + 0.6f);
        var delta = to - from;
        var line = new Line2D
        {
            Points = [Vector2.Zero, Vector2.Zero],
            Width = width,
            DefaultColor = tint with { A = 0f },
            Material = GohanFxKit.Additive(),
            BeginCapMode = Line2D.LineCapMode.Round,
            EndCapMode = Line2D.LineCapMode.Round,
        };
        var core = new Line2D { Points = [Vector2.Zero, Vector2.Zero], Width = width * 0.35f, DefaultColor = Colors.White with { A = 0f }, Material = GohanFxKit.Additive() };
        holder.AddChild(line);
        holder.AddChild(core);
        var tw = holder.CreateTween();
        tw.TweenInterval(delay);
        tw.TweenCallback(Callable.From(() =>
        {
            line.DefaultColor = tint;
            core.DefaultColor = Colors.White;
        }));
        tw.TweenMethod(Callable.From<float>(t =>
        {
            line.SetPointPosition(1, delta * t);
            core.SetPointPosition(1, delta * t);
        }), 0f, 1f, 0.14f).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
        tw.TweenInterval(0.08f);
        tw.TweenProperty(holder, "modulate:a", 0f, 0.25f);
    }

    /// <summary>斩击弧：一道银白新月从右上劈到左下（魔剑斩）。</summary>
    public static void Slash(Node2D layer, Vector2 center, float radius, Color tint)
    {
        var holder = Holder(layer, center, 35, 0.6f);
        holder.Rotation = -0.5f;
        var pts = new Vector2[34];
        for (var i = 0; i <= 16; i++)
        {
            var a = Mathf.Lerp(-1.25f, 1.25f, i / 16f);
            var thick = Mathf.Sin(i / 16f * Mathf.Pi);
            pts[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius;
            pts[33 - i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (radius - 46f * thick);
        }

        var arc = new Polygon2D { Polygon = pts, Color = tint, Material = GohanFxKit.Additive(), Scale = new Vector2(-0.4f, 0.4f) };
        var core = new Polygon2D { Polygon = pts, Color = Colors.White, Material = GohanFxKit.Additive(), Scale = new Vector2(-0.4f, 0.4f) * 0.97f };
        holder.AddChild(arc);
        holder.AddChild(core);
        var tw = holder.CreateTween().SetParallel();
        tw.TweenProperty(arc, "scale", new Vector2(-1f, 1f), 0.12f).SetTrans(Tween.TransitionType.Expo).SetEase(Tween.EaseType.Out);
        tw.TweenProperty(core, "scale", new Vector2(-0.97f, 0.97f), 0.12f).SetTrans(Tween.TransitionType.Expo).SetEase(Tween.EaseType.Out);
        tw.TweenProperty(holder, "rotation", -0.3f, 0.3f);
        tw.TweenProperty(holder, "modulate:a", 0f, 0.3f).SetDelay(0.15f);
    }

    /// <summary>落地冲击：地面冲击环 + 尘土 + 碎石。size 越大越猛。</summary>
    public static void GroundImpact(Node2D layer, Vector2 ground, Color tint, float size)
    {
        var holder = Holder(layer, ground, 28, 1.6f);
        GohanFxKit.SpawnGroundRing(holder, Vector2.Zero, tint, size, 0.45f);
        GohanFxKit.SpawnGroundRing(holder, Vector2.Zero, Colors.White with { A = 0.7f }, size * 0.6f, 0.3f);
        GohanFxKit.SpawnGroundDust(holder, Vector2.Zero, (int)(size / 18f), size * 0.9f, new Color(0.78f, 0.72f, 0.62f, 0.7f), 0.9f);
        GohanFxKit.SpawnDebris(holder, Vector2.Zero, (int)(size / 22f), size * 0.4f, size * 0.55f, 0.75f, 0.06f);
    }

    /// <summary>横扫冲击波：贴地往左推出去的一道光墙（巨足砸地）。</summary>
    public static void Shockwave(Node2D layer, Vector2 from, float distance, Color tint)
    {
        var holder = Holder(layer, from, 27, 1f);
        var wall = new Sprite2D { Texture = GohanFxKit.SoftDot, Material = GohanFxKit.Additive(), Modulate = tint, Scale = new Vector2(0.6f, 2.2f) };
        holder.AddChild(wall);
        var tw = wall.CreateTween().SetParallel();
        tw.TweenProperty(wall, "position", new Vector2(-distance, 0f), 0.42f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        tw.TweenProperty(wall, "scale", new Vector2(1.4f, 1.2f), 0.42f);
        tw.TweenProperty(wall, "modulate:a", 0f, 0.3f).SetDelay(0.2f);
        for (var i = 0; i < 6; i++)
        {
            var x = -distance * (i + 1) / 6f;
            layer.GetTree().CreateTimer(0.07f * i).Timeout += () =>
            {
                if (Alive(layer))
                {
                    GohanFxKit.SpawnDebris(holder, new Vector2(x, 0f), 3, 40f, 110f, 0.55f, 0.02f);
                }
            };
        }
    }

    /// <summary>全屏白闪（大招落地）。</summary>
    public static void ScreenFlash(Node2D layer, Color tint, float life)
    {
        var rect = new ColorRect { Color = tint, Size = new Vector2(8000f, 6000f), MouseFilter = Control.MouseFilterEnum.Ignore };
        var holder = Holder(layer, Vector2.Zero, 90, life + 0.05f);
        holder.AddChild(rect);
        rect.GlobalPosition = new Vector2(-4000f, -3000f);
        rect.CreateTween().TweenProperty(rect, "color:a", 0f, life).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
    }

    /// <summary>眩晕星：头顶三颗小星绕圈。</summary>
    public static void StunStars(Node2D layer, Vector2 head, float seconds)
    {
        var holder = Holder(layer, head, 36, seconds + 0.2f);
        for (var i = 0; i < 3; i++)
        {
            var star = new Polygon2D { Color = new Color(1f, 0.92f, 0.35f), Polygon = StarShape(16f, 7f) };
            holder.AddChild(star);
            var offset = i * Mathf.Tau / 3f;
            star.CreateTween().TweenMethod(Callable.From<float>(t =>
            {
                var a = offset + t * Mathf.Tau * 2.5f;
                star.Position = new Vector2(Mathf.Cos(a) * 60f, Mathf.Sin(a) * 18f);
                star.Rotation = a;
            }), 0f, 1f, seconds);
        }

        holder.CreateTween().TweenProperty(holder, "modulate:a", 0f, 0.2f).SetDelay(seconds);
    }

    private static Vector2[] StarShape(float outer, float inner)
    {
        var pts = new Vector2[10];
        for (var i = 0; i < 10; i++)
        {
            var r = i % 2 == 0 ? outer : inner;
            var a = -Mathf.Pi / 2f + i * Mathf.Pi / 5f;
            pts[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
        }

        return pts;
    }

    /// <summary>唾液：一小团灰白液体抛向目标，命中处溅灰色石屑。</summary>
    public static void StoneSpit(Node2D layer, Vector2 from, Vector2 to)
    {
        const float fly = 0.32f;
        var holder = Holder(layer, from, 30, fly + 1f);
        var delta = to - from;
        var glob = new Sprite2D { Texture = GohanFxKit.SoftDot, Modulate = new Color(0.55f, 0.55f, 0.52f), Scale = Vector2.One * 0.5f };
        glob.AddChild(new Sprite2D { Texture = GohanFxKit.SoftDot, Modulate = new Color(0.95f, 0.95f, 0.9f), Scale = Vector2.One * 0.55f });
        holder.AddChild(glob);
        for (var i = 1; i <= 4; i++)
        {
            var drop = new Sprite2D { Texture = GohanFxKit.SoftDot, Modulate = StoneGray with { A = 0f }, Scale = Vector2.One * (0.4f - i * 0.06f) };
            holder.AddChild(drop);
            var lag = i * 0.035f;
            var dtw = drop.CreateTween();
            dtw.TweenInterval(lag);
            dtw.TweenProperty(drop, "modulate:a", 0.75f, 0.01f);
            dtw.TweenMethod(Callable.From<float>(t => drop.Position = delta * t + new Vector2(0f, -120f * 4f * t * (1f - t))), 0f, 1f, fly);
            dtw.TweenProperty(drop, "modulate:a", 0f, 0.05f);
        }
        var tw = glob.CreateTween();
        tw.TweenMethod(Callable.From<float>(t => glob.Position = delta * t + new Vector2(0f, -120f * 4f * t * (1f - t))), 0f, 1f, fly);
        tw.TweenProperty(glob, "modulate:a", 0f, 0.03f);
        layer.GetTree().CreateTimer(fly).Timeout += () =>
        {
            if (Alive(layer))
            {
                StoneDust(layer, to, 140f);
            }
        };
    }

    /// <summary>灰色石屑一圈溅开（唾液命中、手牌被石化）。</summary>
    public static void StoneDust(Node2D layer, Vector2 at, float size)
    {
        var holder = Holder(layer, at, 33, 1f);
        var puff = new Sprite2D { Texture = GohanFxKit.SoftDot, Modulate = StoneGray with { A = 0.8f }, Scale = Vector2.One * size / 128f };
        holder.AddChild(puff);
        Pop(puff, puff.Scale * 2f, 0.4f, 0.1f, 0.5f);
        for (var i = 0; i < 9; i++)
        {
            var a = Rand(0f, Mathf.Tau);
            var r = Rand(4f, 9f);
            var chip = new Polygon2D { Polygon = [new Vector2(-r, -r), new Vector2(r, -r * 0.6f), new Vector2(r * 0.7f, r), new Vector2(-r * 0.8f, r * 0.7f)], Color = StoneGray.Darkened(Rand(0f, 0.3f)) };
            holder.AddChild(chip);
            var to = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * size * Rand(0.6f, 1.2f);
            var tw = chip.CreateTween().SetParallel();
            tw.TweenProperty(chip, "position", to + new Vector2(0f, 30f), 0.5f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
            tw.TweenProperty(chip, "modulate:a", 0f, 0.25f).SetDelay(0.3f);
        }
    }

    /// <summary>吸收：一团粉色黏体从 from 伸到每张牌的位置，再把光团拖回 from。</summary>
    public static void AbsorbGoo(Node2D layer, Vector2 from, Vector2[] cards)
    {
        foreach (var (card, i) in WithIndex(cards))
        {
            var delay = i * 0.05f;
            var holder = Holder(layer, from, 34, delay + 1.2f);
            var delta = card - from;
            var line = new Line2D { Points = [Vector2.Zero, Vector2.Zero], Width = 34f, DefaultColor = BuuPink with { A = 0.85f }, BeginCapMode = Line2D.LineCapMode.Round, EndCapMode = Line2D.LineCapMode.Round };
            line.WidthCurve = new Curve();
            line.WidthCurve.AddPoint(new Vector2(0f, 1f));
            line.WidthCurve.AddPoint(new Vector2(1f, 0.55f));
            holder.AddChild(line);
            var blob = Glow(holder, BuuPink, Vector2.Zero, 0.55f);
            blob.Modulate = BuuPink with { A = 0f };
            var tw = holder.CreateTween();
            tw.TweenInterval(delay);
            tw.TweenMethod(Callable.From<float>(t => line.SetPointPosition(1, delta * t + new Vector2(0f, -60f * Mathf.Sin(t * Mathf.Pi)))), 0f, 1f, 0.22f)
                .SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
            tw.TweenCallback(Callable.From(() => blob.Modulate = BuuPink));
            tw.TweenMethod(Callable.From<float>(t =>
            {
                var p = delta * (1f - t);
                line.SetPointPosition(1, p);
                blob.Position = p;
            }), 0f, 1f, 0.35f).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.In);
            tw.TweenProperty(holder, "modulate:a", 0f, 0.1f);
        }
    }

    private static System.Collections.Generic.IEnumerable<(T, int)> WithIndex<T>(T[] items)
    {
        for (var i = 0; i < items.Length; i++)
        {
            yield return (items[i], i);
        }
    }

    /// <summary>延时执行，节点没了就不跑。</summary>
    public static void After(Node node, float seconds, Action action)
    {
        if (!Alive(node) || node.GetTree() == null)
        {
            return;
        }

        node.GetTree().CreateTimer(seconds).Timeout += () =>
        {
            if (Alive(node))
            {
                action();
            }
        };
    }
}
