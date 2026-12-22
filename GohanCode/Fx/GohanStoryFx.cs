using Godot;

namespace GohanMod.GohanCode.Fx;

/// <summary>剧情大牌的演出：怒气压迫、无实体残影、赛亚超人登场、悟天落地、直面恐惧。只依赖 Godot，位置一律用全局坐标。</summary>
public static partial class GohanStoryFx
{
    private static readonly Color CrackDark = new(0.1f, 0.07f, 0.06f, 0.9f);
    private static readonly Color AngerGold = new(1f, 0.85f, 0.35f);
    private static readonly Color Spark = new(0.75f, 0.9f, 1f);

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

    // 夹在立绘后面：和气焰一样靠树顺序，不压低 ZIndex，免得掉到背景后面。
    private static Node2D Behind(Node2D layer, Sprite2D model, float life)
    {
        var holder = Holder(layer, Vector2.Zero, model.ZIndex, life);
        if (model.GetParent() == layer)
        {
            layer.MoveChild(holder, model.GetIndex());
        }

        return holder;
    }

    private static Sprite2D Glow(Node2D parent, Color tint, Vector2 at, Vector2 scale, bool ring = false)
    {
        var s = new Sprite2D
        {
            Texture = ring ? GohanFxKit.Ring : GohanFxKit.SoftDot,
            Material = GohanFxKit.Additive(),
            Modulate = tint,
            Position = at,
            Scale = scale,
        };
        parent.AddChild(s);
        return s;
    }

    private static float Rand(float a, float b) => Mathf.Lerp(a, b, GD.Randf());

    // ───────────────────────── 怒气压迫 ─────────────────────────

    /// <summary>
    /// 绝对不饶恕你：脚下地面龟裂、裂缝里透出金光，碎石慢慢浮起悬住，身上窜电弧。
    /// full=false 是攻击牌前摇用的短版（裂缝 + 少量碎石）。
    /// </summary>
    public static void Menace(Node2D layer, Sprite2D model, Vector2 foot, Vector2 center, Vector2 size, bool full)
    {
        var life = full ? 2.2f : 1.3f;
        var ground = Holder(layer, foot, model.ZIndex, life);
        if (model.GetParent() == layer)
        {
            layer.MoveChild(ground, model.GetIndex());
        }
        Cracks(ground, full ? 9 : 6, full ? 260f : 170f, full ? 0.45f : 0.35f, life);
        GohanFxKit.SpawnGroundRing(ground, Vector2.Zero, AngerGold with { A = 0.85f }, full ? 300f : 200f, 0.45f);
        GohanFxKit.SpawnGroundDust(ground, Vector2.Zero, full ? 12 : 6, full ? 220f : 140f, new Color(0.7f, 0.64f, 0.56f, 0.45f), 0.8f);

        var rocks = Holder(layer, foot, model.ZIndex + 1, life);
        LevitateRocks(rocks, full ? 14 : 6, size.X * 1.6f, full ? 1.0f : 0.5f, life);

        if (!full)
        {
            return;
        }

        var back = Behind(layer, model, life);
        for (var i = 0; i < 3; i++)
        {
            var heat = Glow(back, AngerGold with { A = 0f }, center + new Vector2(0f, size.Y * 0.2f), new Vector2(1.6f, 2.6f) * (1f + i * 0.35f));
            var tw = heat.CreateTween().SetParallel();
            tw.TweenProperty(heat, "modulate:a", 0.2f - i * 0.05f, 0.15f).SetDelay(i * 0.08f);
            tw.TweenProperty(heat, "scale", heat.Scale * 1.25f, 1.2f).SetDelay(i * 0.08f).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.Out);
            tw.TweenProperty(heat, "modulate:a", 0f, 0.6f).SetDelay(1.3f);
        }

        var front = Holder(layer, Vector2.Zero, model.ZIndex + 2, life);
        for (var i = 0; i < 12; i++)
        {
            var at = center + new Vector2(Rand(-0.5f, 0.5f) * size.X, Rand(-0.45f, 0.4f) * size.Y);
            Arc(front, at, Rand(70f, 120f), Rand(0f, Mathf.Tau), 0.1f + i * 0.12f + Rand(0f, 0.08f));
        }
    }

    // 裂缝：从脚底往外走的折线，压扁成地面透视。深色缝里一道金线。
    private static void Cracks(Node2D holder, int count, float reach, float glow, float life)
    {
        for (var i = 0; i < count; i++)
        {
            var angle = i * Mathf.Tau / count + Rand(-0.25f, 0.25f);
            var pts = new Vector2[6];
            var p = Vector2.Zero;
            for (var k = 0; k < pts.Length; k++)
            {
                pts[k] = new Vector2(p.X, p.Y * 0.28f);
                var a = angle + Rand(-0.5f, 0.5f);
                p += new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * reach / pts.Length * Rand(0.7f, 1.3f);
            }

            var dark = new Line2D { Width = 7f, DefaultColor = CrackDark, JointMode = Line2D.LineJointMode.Sharp };
            var lit = new Line2D { Width = 1.8f, DefaultColor = AngerGold with { A = glow }, Material = GohanFxKit.Additive() };
            holder.AddChild(dark);
            holder.AddChild(lit);
            var delay = Rand(0f, 0.08f);
            foreach (var line in new[] { dark, lit })
            {
                var target = line;
                target.TweenMethodReveal(pts, 0.22f, delay);
                var fade = target.CreateTween();
                fade.TweenInterval(life - 0.55f);
                fade.TweenProperty(target, "modulate:a", 0f, 0.45f);
            }

            // 分叉
            if (i % 2 == 0)
            {
                var from = pts[2];
                var b = angle + (GD.Randf() < 0.5f ? 0.8f : -0.8f);
                var tip = from + new Vector2(Mathf.Cos(b), Mathf.Sin(b) * 0.28f) * reach * 0.3f;
                var branch = new Line2D { Width = 3f, DefaultColor = CrackDark };
                holder.AddChild(branch);
                branch.TweenMethodReveal([from, from.Lerp(tip, 0.5f) + new Vector2(0f, Rand(-4f, 4f)), tip], 0.15f, delay + 0.12f);
                var fade = branch.CreateTween();
                fade.TweenInterval(life - 0.55f);
                fade.TweenProperty(branch, "modulate:a", 0f, 0.45f);
            }
        }
    }

    private static void TweenMethodReveal(this Line2D line, Vector2[] pts, float duration, float delay)
    {
        line.Points = [pts[0], pts[0]];
        var tw = line.CreateTween();
        tw.TweenInterval(delay);
        tw.TweenMethod(Callable.From<float>(t =>
        {
            if (!GodotObject.IsInstanceValid(line))
            {
                return;
            }

            var f = t * (pts.Length - 1);
            var n = Mathf.Min((int)f, pts.Length - 2);
            var shown = new Vector2[n + 2];
            for (var k = 0; k <= n; k++)
            {
                shown[k] = pts[k];
            }

            shown[n + 1] = pts[n].Lerp(pts[n + 1], f - n);
            line.Points = shown;
        }), 0f, 1f, duration);
    }

    // 碎石浮空：慢慢升起、悬着轻轻上下晃，最后落回去。
    private static void LevitateRocks(Node2D holder, int count, float spread, float height, float life)
    {
        for (var i = 0; i < count; i++)
        {
            var s = Rand(5f, 14f);
            var shade = Rand(0.5f, 0.85f);
            var rock = new Polygon2D
            {
                Polygon = [new(-s, -s * 0.7f), new(s * 0.6f, -s), new(s, s * 0.5f), new(-s * 0.4f, s)],
                Color = new Color(0.42f * shade, 0.37f * shade, 0.33f * shade, 0f),
                // 两侧散开，不挡在身前。
                Position = new Vector2((GD.Randf() < 0.5f ? -1f : 1f) * Rand(0.3f, 1f) * spread * 0.5f, Rand(-6f, 8f)),
                Rotation = Rand(0f, Mathf.Tau),
            };
            holder.AddChild(rock);
            var delay = Rand(0.05f, 0.35f);
            var rise = Rand(60f, 170f) * height;
            var top = rock.Position + new Vector2(Rand(-10f, 10f), -rise);
            var tw = rock.CreateTween();
            tw.TweenInterval(delay);
            tw.TweenProperty(rock, "color:a", 1f, 0.1f);
            tw.TweenProperty(rock, "position", top, 0.7f).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.Out);
            var hover = life - delay - 1.2f;
            for (var k = 0; hover > 0.2f && k < 3; k++, hover -= 0.3f)
            {
                tw.TweenProperty(rock, "position", top + new Vector2(0f, k % 2 == 0 ? 6f : -2f), 0.3f).SetTrans(Tween.TransitionType.Sine);
            }

            tw.TweenProperty(rock, "position", rock.Position + new Vector2(0f, 4f), 0.3f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
            tw.Parallel().TweenProperty(rock, "color:a", 0f, 0.3f);
            var spin = rock.CreateTween();
            spin.TweenProperty(rock, "rotation", rock.Rotation + Rand(-1.5f, 1.5f), life);
        }
    }

    // 超二电弧：折线闪两下就灭。
    private static void Arc(Node2D holder, Vector2 at, float length, float angle, float delay)
    {
        var dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
        var pts = new Vector2[7];
        for (var k = 0; k < pts.Length; k++)
        {
            pts[k] = at + dir * length * k / (pts.Length - 1) + dir.Orthogonal() * (k == 0 || k == pts.Length - 1 ? 0f : Rand(-16f, 16f));
        }

        var line = new Line2D { Points = pts, Width = 3.2f, DefaultColor = Spark with { A = 0f }, Material = GohanFxKit.Additive(), JointMode = Line2D.LineJointMode.Sharp };
        holder.AddChild(line);
        var tw = line.CreateTween();
        tw.TweenInterval(delay);
        tw.TweenProperty(line, "default_color:a", 1f, 0.01f);
        tw.TweenInterval(0.05f);
        tw.TweenProperty(line, "default_color:a", 0.15f, 0.03f);
        tw.TweenProperty(line, "default_color:a", 0.9f, 0.01f);
        tw.TweenInterval(0.04f);
        tw.TweenProperty(line, "default_color:a", 0f, 0.08f);
    }

    /// <summary>野兽饭蓄力时每隔一会儿爆一次的威压：脚下紫色冲击环和扬尘，碎石被震起，身边两道粗紫电。</summary>
    public static void BeastPressure(Node2D layer, Sprite2D model, Vector2 foot, Vector2 center, Vector2 size)
    {
        var violet = new Color(0.7f, 0.4f, 1f);
        var ground = Holder(layer, foot, model.ZIndex, 1.3f);
        if (model.GetParent() == layer)
        {
            layer.MoveChild(ground, model.GetIndex());
        }

        GohanFxKit.SpawnGroundRing(ground, Vector2.Zero, violet with { A = 0.9f }, size.X * 0.95f, 0.4f);
        GohanFxKit.SpawnGroundRing(ground, new Vector2(0f, -3f), new Color(1f, 0.9f, 1f, 0.6f), size.X * 0.6f, 0.28f);
        GohanFxKit.SpawnGroundDust(ground, Vector2.Zero, 8, size.X * 0.8f, new Color(0.72f, 0.66f, 0.7f, 0.4f), 0.7f);
        var rocks = Holder(layer, foot, model.ZIndex + 1, 1.3f);
        LevitateRocks(rocks, 5, size.X * 1.8f, 0.6f, 1.3f);
        var front = Holder(layer, Vector2.Zero, model.ZIndex + 2, 0.6f);
        for (var i = 0; i < 2; i++)
        {
            var at = center + new Vector2((i == 0 ? -1f : 1f) * size.X * Rand(0.3f, 0.5f), Rand(-0.35f, 0.3f) * size.Y);
            var line = BoltLine(at, Rand(90f, 140f), Rand(0f, Mathf.Tau));
            line.Width = 4f;
            line.DefaultColor = new Color(0.85f, 0.65f, 1f);
            front.AddChild(line);
            var tw = line.CreateTween();
            tw.TweenInterval(i * 0.08f);
            tw.TweenProperty(line, "modulate:a", 0.2f, 0.04f);
            tw.TweenProperty(line, "modulate:a", 1f, 0.02f);
            tw.TweenProperty(line, "modulate:a", 0f, 0.2f);
        }
    }

    private static Line2D BoltLine(Vector2 at, float length, float angle)
    {
        var dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
        var pts = new Vector2[7];
        for (var k = 0; k < pts.Length; k++)
        {
            pts[k] = at + dir * length * k / (pts.Length - 1) + dir.Orthogonal() * (k == 0 || k == pts.Length - 1 ? 0f : Rand(-16f, 16f));
        }

        return new Line2D { Points = pts, Material = GohanFxKit.Additive(), JointMode = Line2D.LineJointMode.Sharp };
    }

    // ───────────────────────── 无实体 ─────────────────────────

    /// <summary>再见，鸟山明：人变得半透明闪烁，几道暖白残影向两边散开上浮，光点慢慢飘走。</summary>
    public static void Phantom(Node2D layer, Sprite2D model, Vector2 center, Vector2 size)
    {
        var flicker = model.CreateTween();
        flicker.TweenProperty(model, "self_modulate:a", 0.3f, 0.12f);
        flicker.TweenProperty(model, "self_modulate:a", 0.75f, 0.1f);
        flicker.TweenProperty(model, "self_modulate:a", 0.4f, 0.12f);
        flicker.TweenInterval(0.35f);
        flicker.TweenProperty(model, "self_modulate:a", 1f, 0.6f).SetTrans(Tween.TransitionType.Sine);

        var holder = Holder(layer, Vector2.Zero, model.ZIndex + 1, 2.4f);
        float[] offsets = [-1f, 1f, -2f, 2f];
        for (var i = 0; i < offsets.Length; i++)
        {
            var ghost = GohanFxKit.CopyLook(model);
            ghost.Material = GohanFxKit.Silhouette(new Color(1f, 0.93f, 0.78f), 1f);
            ghost.Modulate = new Color(1f, 1f, 1f, 0f);
            holder.AddChild(ghost);
            ghost.GlobalTransform = model.GlobalTransform;
            ghost.GlobalPosition = model.GlobalPosition;
            var delay = 0.05f + i * 0.12f;
            var to = model.GlobalPosition + new Vector2(offsets[i] * 46f, -18f * Mathf.Abs(offsets[i]));
            var tw = ghost.CreateTween().SetParallel();
            tw.TweenProperty(ghost, "modulate:a", 0.42f / Mathf.Abs(offsets[i]), 0.06f).SetDelay(delay);
            tw.TweenProperty(ghost, "global_position", to, 0.8f).SetDelay(delay).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
            tw.TweenProperty(ghost, "modulate:a", 0f, 0.55f).SetDelay(delay + 0.3f);
        }

        var wash = GohanFxKit.CopyLook(model);
        wash.Material = GohanFxKit.Silhouette(Colors.White, 1f);
        wash.Modulate = new Color(1f, 1f, 1f, 0.7f);
        holder.AddChild(wash);
        wash.GlobalTransform = model.GlobalTransform;
        wash.GlobalPosition = model.GlobalPosition;
        wash.CreateTween().TweenProperty(wash, "modulate:a", 0f, 0.45f);

        for (var i = 0; i < 22; i++)
        {
            var start = center + new Vector2(Rand(-0.4f, 0.4f) * size.X, Rand(-0.4f, 0.45f) * size.Y);
            var mote = Glow(holder, new Color(1f, 0.88f, 0.55f, 0f), start, Vector2.One * Rand(0.06f, 0.13f));
            var delay = Rand(0.1f, 0.9f);
            var rise = Rand(90f, 200f);
            var tw = mote.CreateTween().SetParallel();
            tw.TweenProperty(mote, "modulate:a", Rand(0.6f, 1f), 0.2f).SetDelay(delay);
            tw.TweenProperty(mote, "position:y", start.Y - rise, 1.3f).SetDelay(delay).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.Out);
            tw.TweenProperty(mote, "position:x", start.X + Rand(-30f, 30f), 1.3f).SetDelay(delay).SetTrans(Tween.TransitionType.Sine);
            tw.TweenProperty(mote, "modulate:a", 0f, 0.5f).SetDelay(delay + 0.8f);
        }
    }

    // ───────────────────────── 赛亚超人登场 ─────────────────────────

    /// <summary>登场姿势：身后红黄蓝三朵彩烟依次炸开（特摄式），四周漫画集中线，头顶一颗闪光。</summary>
    public static void SentaiPose(Node2D layer, Sprite2D model, Vector2 center, Vector2 size, Vector2 foot)
    {
        var back = Behind(layer, model, 1.8f);
        Color[] colors = [new(1f, 0.3f, 0.25f), new(1f, 0.85f, 0.25f), new(0.3f, 0.6f, 1f)];
        float[] xs = [-0.7f, 0f, 0.7f];
        for (var i = 0; i < 3; i++)
        {
            var at = foot + new Vector2(xs[i] * size.X, -size.Y * (i == 1 ? 0.62f : 0.42f));
            Explosion(back, at, colors[i], i == 1 ? 1.25f : 1f, 0.05f + i * 0.13f);
        }

        var lines = Holder(layer, center, model.ZIndex + 1, 0.9f);
        for (var i = 0; i < 36; i++)
        {
            var a = i * Mathf.Tau / 36f + Rand(-0.05f, 0.05f);
            var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a) * 0.8f);
            var inner = size.Y * Rand(0.62f, 0.8f);
            var outer = size.Y * Rand(1.05f, 1.35f);
            var side = dir.Orthogonal() * Rand(3f, 7f);
            var spike = new Polygon2D
            {
                Polygon = [dir * outer + side, dir * inner, dir * outer - side],
                Color = new Color(1f, 1f, 1f, 0f),
            };
            lines.AddChild(spike);
            var tw = spike.CreateTween();
            tw.TweenInterval(0.08f + Rand(0f, 0.06f));
            tw.TweenProperty(spike, "color:a", 0.75f, 0.03f);
            tw.TweenInterval(0.25f);
            tw.TweenProperty(spike, "color:a", 0f, 0.3f);
        }

        var head = center + new Vector2(size.X * 0.12f, -size.Y * 0.36f);
        var glint = new Polygon2D { Polygon = Star(4, 38f, 5f), Color = Colors.White, Material = GohanFxKit.Additive(), Position = head - center, Scale = Vector2.Zero };
        lines.AddChild(glint);
        var gt = glint.CreateTween();
        gt.TweenInterval(0.42f);
        gt.TweenProperty(glint, "scale", Vector2.One * 1.2f, 0.1f).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        gt.Parallel().TweenProperty(glint, "rotation", 0.8f, 0.4f);
        gt.TweenProperty(glint, "scale", Vector2.Zero, 0.18f);
        var halo = Glow(lines, Colors.White with { A = 0f }, head - center, Vector2.One * 0.3f);
        var ht = halo.CreateTween();
        ht.TweenInterval(0.42f);
        ht.TweenProperty(halo, "modulate:a", 0.9f, 0.05f);
        ht.TweenProperty(halo, "modulate:a", 0f, 0.25f);
    }

    // 彩烟爆炸：一团亮芯 + 一圈鼓起来的烟球往上翻。
    private static void Explosion(Node2D holder, Vector2 at, Color tint, float scale, float delay)
    {
        var core = Glow(holder, Colors.White with { A = 0f }, at, Vector2.One * 0.5f * scale);
        var ct = core.CreateTween();
        ct.TweenInterval(delay);
        ct.TweenProperty(core, "modulate:a", 1f, 0.02f);
        ct.Parallel().TweenProperty(core, "scale", Vector2.One * 1.8f * scale, 0.12f).SetTrans(Tween.TransitionType.Expo).SetEase(Tween.EaseType.Out);
        ct.TweenProperty(core, "modulate:a", 0f, 0.2f);

        // 卡通烟团：实心圆 + 左上一块亮面，鼓出去后变灰往上飘。
        for (var i = 0; i < 12; i++)
        {
            // 后三团留在中间把空心填上。
            var a = i * Mathf.Tau / 9f + Rand(-0.2f, 0.2f);
            var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a) * 0.75f - 0.35f) * (i >= 9 ? 0.3f : 1f);
            var r = Rand(26f, 38f) * scale * (i >= 9 ? 1.3f : 1f);
            var puff = new Polygon2D { Polygon = Circle(r, 20), Color = tint.Darkened(0.15f), Position = at, Scale = Vector2.One * 0.3f, Modulate = new Color(1f, 1f, 1f, 0f) };
            puff.AddChild(new Polygon2D { Polygon = Circle(r * 0.62f, 16), Color = tint.Lightened(0.35f), Position = new Vector2(-r * 0.22f, -r * 0.25f) });
            holder.AddChild(puff);
            var d = delay + Rand(0f, 0.04f);
            var to = at + dir * Rand(50f, 85f) * scale;
            var tw = puff.CreateTween().SetParallel();
            tw.TweenProperty(puff, "modulate:a", 1f, 0.02f).SetDelay(d);
            tw.TweenProperty(puff, "position", to, 0.4f).SetDelay(d).SetTrans(Tween.TransitionType.Expo).SetEase(Tween.EaseType.Out);
            tw.TweenProperty(puff, "scale", Vector2.One * Rand(0.95f, 1.2f), 0.35f).SetDelay(d).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
            tw.TweenProperty(puff, "modulate", new Color(0.8f, 0.78f, 0.76f, 0f), 0.6f).SetDelay(d + 0.45f);
            tw.TweenProperty(puff, "scale", Vector2.One * 0.5f, 0.6f).SetDelay(d + 0.45f);
            tw.TweenProperty(puff, "position:y", to.Y - 70f * scale, 0.9f).SetDelay(d + 0.3f).SetTrans(Tween.TransitionType.Sine);
        }
    }

    private static Vector2[] Circle(float r, int n)
    {
        var pts = new Vector2[n];
        for (var i = 0; i < n; i++)
        {
            pts[i] = new Vector2(Mathf.Cos(i * Mathf.Tau / n), Mathf.Sin(i * Mathf.Tau / n)) * r;
        }

        return pts;
    }

    // ───────────────────────── 悟天落地 ─────────────────────────

    /// <summary>悟天从天上掉下来：落地一圈尘土和冲击环，蹲一下再站直。</summary>
    public static void GotenDrop(Node2D layer, Sprite2D sprite, Vector2 rest, System.Action onLanded = null)
    {
        var baseScale = sprite.Scale;
        sprite.Position = rest + new Vector2(0f, -520f);
        sprite.Scale = baseScale * new Vector2(0.85f, 1.2f);
        var tw = sprite.CreateTween();
        tw.TweenProperty(sprite, "position", rest, 0.28f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        tw.Parallel().TweenProperty(sprite, "scale", baseScale * new Vector2(0.9f, 1.12f), 0.28f);
        tw.TweenCallback(Callable.From(() =>
        {
            if (!GodotObject.IsInstanceValid(layer))
            {
                return;
            }

            var foot = layer.GlobalPosition;
            var holder = Holder(layer, foot, sprite.ZIndex + 1, 1f);
            GohanFxKit.SpawnGroundRing(holder, Vector2.Zero, new Color(1f, 0.95f, 0.8f, 0.9f), 190f, 0.35f);
            GohanFxKit.SpawnGroundDust(holder, Vector2.Zero, 10, 150f, new Color(0.78f, 0.72f, 0.64f, 0.55f), 0.6f);
            GohanFxKit.SpawnDebris(holder, Vector2.Zero, 6, 50f, 60f, 0.45f, 0.05f);
        }));
        tw.TweenProperty(sprite, "scale", baseScale * new Vector2(1.18f, 0.82f), 0.06f);
        tw.TweenProperty(sprite, "scale", baseScale, 0.22f).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        if (onLanded != null)
        {
            tw.TweenCallback(Callable.From(onLanded));
        }
    }

    // ───────────────────────── 直面恐惧 ─────────────────────────

    /// <summary>直面恐惧：一层蓝灰色的影子罩住全身，从里面裂开、碎片四散，金光透出来。</summary>
    public static void FearBreak(Node2D layer, Sprite2D model, Vector2 center, Vector2 size)
    {
        var holder = Holder(layer, Vector2.Zero, model.ZIndex + 1, 1.6f);
        var shell = GohanFxKit.CopyLook(model);
        shell.Material = GohanFxKit.Silhouette(new Color(0.22f, 0.27f, 0.42f), 1f);
        shell.Modulate = new Color(1f, 1f, 1f, 0f);
        holder.AddChild(shell);
        shell.GlobalTransform = model.GlobalTransform;
        shell.GlobalPosition = model.GlobalPosition;
        var st = shell.CreateTween();
        st.TweenProperty(shell, "modulate:a", 0.8f, 0.15f);
        for (var k = 0; k < 4; k++)
        {
            st.TweenProperty(shell, "global_position", model.GlobalPosition + new Vector2(k % 2 == 0 ? 5f : -5f, 0f), 0.04f);
        }

        st.TweenProperty(shell, "modulate:a", 0f, 0.06f);

        var crack = new Node2D();
        holder.AddChild(crack);
        crack.GlobalPosition = center;
        for (var i = 0; i < 6; i++)
        {
            var a = i * Mathf.Tau / 6f + Rand(-0.3f, 0.3f);
            var pts = new Vector2[4];
            var p = Vector2.Zero;
            for (var k = 0; k < pts.Length; k++)
            {
                pts[k] = p;
                var b = a + Rand(-0.45f, 0.45f);
                p += new Vector2(Mathf.Cos(b), Mathf.Sin(b)) * size.Y * 0.12f;
            }

            var line = new Line2D { Width = 3f, DefaultColor = new Color(1f, 0.92f, 0.65f), Material = GohanFxKit.Additive() };
            crack.AddChild(line);
            line.TweenMethodReveal(pts, 0.12f, 0.15f);
            var fade = line.CreateTween();
            fade.TweenInterval(0.33f);
            fade.TweenProperty(line, "modulate:a", 0f, 0.08f);
        }

        var burst = Holder(layer, center, model.ZIndex + 2, 1.4f);
        var flash = Glow(burst, Colors.White with { A = 0f }, Vector2.Zero, Vector2.One * 0.6f);
        var ft = flash.CreateTween();
        ft.TweenInterval(0.33f);
        ft.TweenProperty(flash, "modulate:a", 1f, 0.02f);
        ft.Parallel().TweenProperty(flash, "scale", Vector2.One * 3.2f, 0.18f).SetTrans(Tween.TransitionType.Expo).SetEase(Tween.EaseType.Out);
        ft.TweenProperty(flash, "modulate:a", 0f, 0.3f);
        var ring = Glow(burst, AngerGold with { A = 0f }, Vector2.Zero, Vector2.One * 0.4f, ring: true);
        var rt = ring.CreateTween();
        rt.TweenInterval(0.33f);
        rt.TweenProperty(ring, "modulate:a", 1f, 0.02f);
        rt.Parallel().TweenProperty(ring, "scale", Vector2.One * 4.2f, 0.4f).SetTrans(Tween.TransitionType.Expo).SetEase(Tween.EaseType.Out);
        rt.Parallel().TweenProperty(ring, "modulate:a", 0f, 0.4f).SetDelay(0.05f);

        for (var i = 0; i < 26; i++)
        {
            var at = new Vector2(Rand(-0.38f, 0.38f) * size.X, Rand(-0.42f, 0.42f) * size.Y);
            var dir = (at + new Vector2(Rand(-8f, 8f), Rand(-8f, 8f))).Normalized();
            var s = Rand(10f, 24f);
            var shard = new Polygon2D
            {
                Polygon = [new(-s * 0.5f, -s * 0.35f), new(s, 0f), new(-s * 0.3f, s * 0.55f)],
                Color = new Color(0.26f, 0.31f, 0.48f, 0f),
                Position = at,
                Rotation = Rand(0f, Mathf.Tau),
            };
            burst.AddChild(shard);
            var tw = shard.CreateTween().SetParallel();
            tw.TweenProperty(shard, "color:a", 0.95f, 0.01f).SetDelay(0.33f);
            tw.TweenProperty(shard, "position", at + dir * Rand(120f, 240f) + new Vector2(0f, 60f), 0.7f).SetDelay(0.33f).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
            tw.TweenProperty(shard, "rotation", shard.Rotation + Rand(-4f, 4f), 0.7f).SetDelay(0.33f);
            tw.TweenProperty(shard, "color:a", 0f, 0.3f).SetDelay(0.75f);
        }

        for (var i = 0; i < 10; i++)
        {
            var a = i * Mathf.Tau / 10f + Rand(-0.2f, 0.2f);
            var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            var side = dir.Orthogonal() * 7f;
            var ray = new Polygon2D
            {
                Polygon = [dir * 30f + side, dir * size.Y * 0.75f, dir * 30f - side],
                Color = AngerGold with { A = 0f },
                Material = GohanFxKit.Additive(),
            };
            burst.AddChild(ray);
            var tw = ray.CreateTween();
            tw.TweenInterval(0.34f);
            tw.TweenProperty(ray, "color:a", 0.85f, 0.02f);
            tw.TweenProperty(ray, "color:a", 0f, 0.35f);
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
