using Godot;

namespace GohanMod.GohanCode.Fx;

// 栽培人：破土而出、酸液、抱住发光、自爆、种子遗物的小爆炸。全局坐标。
public static partial class GohanStoryFx
{
    private static readonly Color SaibaGreen = new(0.55f, 1f, 0.35f);
    private static readonly Color SaibaCore = new(0.92f, 1f, 0.85f);
    private static readonly Color Dirt = new(0.42f, 0.3f, 0.18f);

    /// <summary>脚下土块翻起来：破土登场用。</summary>
    public static void DirtBurst(Node2D layer, Vector2 foot, float width, int z)
    {
        var holder = Holder(layer, foot, z + 1, 1.2f);
        for (var i = 0; i < 16; i++)
        {
            var w = Rand(8f, 18f);
            var chunk = new Polygon2D
            {
                Polygon = [new(-w * 0.5f, -w * 0.3f), new(w * 0.4f, -w * 0.5f), new(w * 0.5f, w * 0.3f), new(-w * 0.3f, w * 0.5f)],
                Color = Dirt.Lightened(Rand(0f, 0.25f)),
                Position = new Vector2(Rand(-0.5f, 0.5f) * width, 0f),
            };
            holder.AddChild(chunk);
            var start = chunk.Position;
            var v = new Vector2(Rand(-260f, 260f), Rand(-620f, -360f));
            var life = Rand(0.6f, 0.95f);
            var tw = chunk.CreateTween().SetParallel();
            tw.TweenMethod(Callable.From<float>(t =>
            {
                chunk.Position = start + v * t + new Vector2(0f, 900f * t * t);
                chunk.Rotation = t * 8f;
            }), 0f, life, life);
            tw.TweenProperty(chunk, "modulate:a", 0f, 0.25f).SetDelay(life - 0.25f);
        }

        var dust = Glow(holder, new Color(0.6f, 0.5f, 0.35f, 0.45f), Vector2.Zero, new Vector2(width / 128f, 0.35f));
        dust.Material = null;
        var dt = dust.CreateTween().SetParallel();
        dt.TweenProperty(dust, "scale", new Vector2(width / 80f, 0.6f), 0.6f);
        dt.TweenProperty(dust, "modulate:a", 0f, 0.8f);
    }

    /// <summary>酸液：一团绿液抛物线飞向目标，落地溅开冒烟。</summary>
    public static void AcidSpit(Node2D layer, Vector2 from, Vector2 to, int z)
    {
        const float fly = 0.3f;
        var holder = Holder(layer, from, z + 2, fly + 1f);
        var glob = Glow(holder, SaibaGreen, Vector2.Zero, Vector2.One * 0.5f);
        var core = Glow(glob, SaibaCore, Vector2.Zero, Vector2.One * 0.5f);
        var delta = to - from;
        glob.CreateTween().TweenMethod(Callable.From<float>(t =>
        {
            glob.Position = delta * t + new Vector2(0f, -160f * 4f * t * (1f - t));
        }), 0f, 1f, fly);
        glob.CreateTween().TweenProperty(glob, "modulate:a", 0f, 0.05f).SetDelay(fly);

        for (var i = 0; i < 10; i++)
        {
            var drop = Glow(holder, SaibaGreen, delta, Vector2.One * Rand(0.12f, 0.22f));
            drop.Modulate = SaibaGreen with { A = 0f };
            var dir = new Vector2(Rand(-1f, 1f), Rand(-1f, -0.2f)).Normalized() * Rand(60f, 140f);
            var tw = drop.CreateTween();
            tw.TweenInterval(fly);
            tw.TweenProperty(drop, "modulate:a", 1f, 0.01f);
            tw.Parallel().TweenProperty(drop, "position", delta + dir, 0.35f).SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Quad);
            tw.TweenProperty(drop, "modulate:a", 0f, 0.3f);
        }

        var smoke = Glow(holder, new Color(0.5f, 0.75f, 0.3f, 0f), delta, Vector2.One * 0.6f);
        smoke.Material = null;
        var st = smoke.CreateTween();
        st.TweenInterval(fly);
        st.TweenProperty(smoke, "modulate:a", 0.5f, 0.05f);
        st.Parallel().TweenProperty(smoke, "scale", Vector2.One * 1.4f, 0.7f);
        st.Parallel().TweenProperty(smoke, "position", delta + new Vector2(0f, -60f), 0.7f);
        st.TweenProperty(smoke, "modulate:a", 0f, 0.3f);
    }

    /// <summary>抱住后身体一直鼓胀发光，返回的节点挂在立绘上，自爆或死掉时一起没。</summary>
    public static Node2D GrabGlow(Sprite2D model)
    {
        var holder = new Node2D { Name = "SaibaGrabGlow" };
        model.AddChild(holder);
        var size = model.GetRect().Size;
        var glow = Glow(holder, SaibaGreen with { A = 0.7f }, model.GetRect().GetCenter(), Vector2.One * (size.X / 128f));
        var core = Glow(holder, SaibaCore with { A = 0.5f }, model.GetRect().GetCenter(), Vector2.One * (size.X / 220f));
        foreach (var s in new[] { glow, core })
        {
            var tw = s.CreateTween().SetLoops();
            tw.TweenProperty(s, "modulate:a", s.Modulate.A, 0.18f);
            tw.TweenProperty(s, "modulate:a", s.Modulate.A * 0.35f, 0.18f);
        }

        return holder;
    }

    /// <summary>自爆：白闪、绿色冲击环、光柱和碎片，比赛亚超人装爆衣大一圈。</summary>
    public static void SelfDestruct(Node2D layer, Vector2 center, float size, int z)
    {
        var holder = Holder(layer, center, z + 3, 1.6f);
        var flash = Glow(holder, Colors.White, Vector2.Zero, Vector2.One * 0.5f);
        var ft = flash.CreateTween().SetParallel();
        ft.TweenProperty(flash, "scale", Vector2.One * (size / 110f), 0.16f).SetTrans(Tween.TransitionType.Expo).SetEase(Tween.EaseType.Out);
        ft.TweenProperty(flash, "modulate:a", 0f, 0.3f).SetDelay(0.08f);

        var ball = Glow(holder, SaibaGreen, Vector2.Zero, Vector2.One * 0.6f);
        var bt = ball.CreateTween().SetParallel();
        bt.TweenProperty(ball, "scale", Vector2.One * (size / 120f), 0.35f).SetEase(Tween.EaseType.Out);
        bt.TweenProperty(ball, "modulate:a", 0f, 0.7f).SetDelay(0.15f);

        for (var i = 0; i < 2; i++)
        {
            var ring = Glow(holder, (i == 0 ? SaibaCore : SaibaGreen) with { A = 0.9f }, Vector2.Zero, Vector2.One * 0.3f, ring: true);
            var rt = ring.CreateTween().SetParallel();
            rt.TweenProperty(ring, "scale", new Vector2(size / 75f, size / 120f) * (1f + i * 0.45f), 0.5f + i * 0.15f).SetDelay(i * 0.08f).SetEase(Tween.EaseType.Out);
            rt.TweenProperty(ring, "modulate:a", 0f, 0.55f + i * 0.15f).SetDelay(i * 0.08f);
        }

        for (var i = 0; i < 22; i++)
        {
            var shard = Glow(holder, i % 3 == 0 ? SaibaCore : SaibaGreen, Vector2.Zero, new Vector2(Rand(0.25f, 0.5f), Rand(0.06f, 0.1f)));
            var a = Rand(0f, Mathf.Tau);
            shard.Rotation = a;
            var dist = Rand(size * 0.6f, size * 1.4f);
            var st = shard.CreateTween().SetParallel();
            st.TweenProperty(shard, "position", Vector2.FromAngle(a) * dist, 0.45f).SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Cubic);
            st.TweenProperty(shard, "modulate:a", 0f, 0.5f).SetDelay(0.1f);
        }
    }

    /// <summary>种子遗物：目标脚下冒出嫩芽，一鼓一炸。</summary>
    public static void SeedPop(Node2D layer, Vector2 foot, int z)
    {
        var holder = Holder(layer, foot, z + 2, 1.1f);
        var sprout = new Polygon2D
        {
            Polygon = [new(-6f, 0f), new(-14f, -26f), new(0f, -14f), new(14f, -26f), new(6f, 0f)],
            Color = SaibaGreen.Darkened(0.2f),
            Scale = new Vector2(0.2f, 0.2f),
        };
        holder.AddChild(sprout);
        var tw = sprout.CreateTween();
        tw.TweenProperty(sprout, "scale", Vector2.One * 1.6f, 0.3f).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        tw.TweenProperty(sprout, "scale", Vector2.One * 2.2f, 0.12f);
        tw.TweenProperty(sprout, "modulate:a", 0f, 0.05f);
        holder.CreateTween().TweenCallback(Callable.From(() => SelfDestruct(layer, foot + new Vector2(0f, -40f), 110f, z))).SetDelay(0.42f);
    }
}
