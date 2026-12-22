using Godot;

namespace GohanMod.GohanCode.Fx;

// 篝火两段演出。锻造：每敲一下卡面上跳一道白色电弧，第三下卡后泛白、往上冒几颗火星。
// 回血：脚下暖光、几缕热气往上飘，头顶弹出琪琪的饭。
public static class GohanRestSiteFx
{
    private static readonly Color Core = new(1f, 0.98f, 0.94f);
    private static readonly Color Glow = new(0.95f, 0.9f, 1f);
    private static readonly Color Warm = new(1f, 0.72f, 0.4f);

    // beat 为 1~3，对应原版三组火花。
    public static void SmithBeat(Node parent, Vector2 globalPos, int beat)
    {
        var root = new Node2D { ZIndex = 5 };
        parent.AddChild(root);
        root.GlobalPosition = globalPos;
        var heavy = beat == 3;

        var angle = (float)GD.RandRange(0, Mathf.Pi);
        Bolt(root, angle, heavy ? 1.15f : 0.9f);
        if (heavy)
        {
            Bolt(root, angle + Mathf.Pi * 0.4f, 1f);
        }

        var ring = Dot(root, GohanFxKit.Ring, Glow, heavy ? 0.6f : 0.4f, 0.8f);
        var rt = ring.CreateTween().SetParallel(true);
        rt.TweenProperty(ring, "scale", Vector2.One * (heavy ? 2.9f : 2.2f), 0.22f).SetTrans(Tween.TransitionType.Expo).SetEase(Tween.EaseType.Out);
        rt.TweenProperty(ring, "modulate:a", 0f, 0.18f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);

        if (heavy)
        {
            var glow = Dot(root, GohanFxKit.SoftDot, Glow, 0f, 3f);
            glow.ZIndex = -1;
            var gt = glow.CreateTween();
            gt.TweenProperty(glow, "modulate:a", 0.3f, 0.06f);
            gt.TweenProperty(glow, "modulate:a", 0f, 0.55f);

            for (var i = 0; i < 9; i++)
            {
                var spark = Dot(root, GohanFxKit.SoftDot, Core, 0.95f, 1f);
                spark.Scale = new Vector2(0.035f, 0.16f);
                spark.Position = new Vector2((float)GD.RandRange(-120, 120), (float)GD.RandRange(-40, 60));
                var delay = (float)GD.RandRange(0, 0.12);
                var life = (float)GD.RandRange(0.45, 0.7);
                var st = spark.CreateTween().SetParallel(true);
                st.TweenProperty(spark, "position", spark.Position + new Vector2((float)GD.RandRange(-20, 20), -(float)GD.RandRange(110, 190)), life)
                    .SetDelay(delay).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
                st.TweenProperty(spark, "modulate:a", 0f, life * 0.6f).SetDelay(delay + life * 0.4f);
            }
        }

        GohanFxKit.FreeLater(root, 1.1f);
    }

    // feet 是角色脚底，head 是头顶上方放饭碗的位置，都是全局坐标。整段约 2 秒。
    public static void Rest(Node parent, Vector2 feet, Vector2 head)
    {
        var root = new Node2D { ZIndex = 5 };
        parent.AddChild(root);
        root.GlobalPosition = feet;

        var pool = Dot(root, GohanFxKit.SoftDot, Warm, 0f, 1f);
        pool.Scale = new Vector2(2.4f, 0.5f);
        var pt = pool.CreateTween();
        pt.TweenProperty(pool, "modulate:a", 0.38f, 0.5f).SetTrans(Tween.TransitionType.Sine);
        pt.TweenInterval(0.8f);
        pt.TweenProperty(pool, "modulate:a", 0f, 0.8f).SetTrans(Tween.TransitionType.Sine);

        // 热气从脚边两侧升起，不压在立绘身上。
        for (var i = 0; i < 4; i++)
        {
            var side = i % 2 == 0 ? -1f : 1f;
            Wisp(root, new Vector2(side * (float)GD.RandRange(95, 135), -10f), 0.1f + i * 0.2f, (head - feet).Length() * 0.6f);
        }

        root.GetTree().CreateTimer(0.35f).Timeout += () => GohanMealFx.Play(parent, head);
        GohanFxKit.FreeLater(root, 2.8f);
    }

    // 一道锯齿电弧：从卡面一侧跳到另一侧，亮两下就收。
    internal static void Bolt(Node2D root, float angle, float size)
    {
        var dir = Vector2.FromAngle(angle);
        var from = -dir * 130f * size;
        var to = dir * 130f * size;
        var normal = new Vector2(-dir.Y, dir.X);
        var pts = new Vector2[9];
        for (var i = 0; i < pts.Length; i++)
        {
            var k = (float)i / (pts.Length - 1);
            var jag = i == 0 || i == pts.Length - 1 ? 0f : (float)GD.RandRange(-22, 22) * size;
            pts[i] = from.Lerp(to, k) + normal * jag;
        }

        var glow = new Line2D { Points = pts, Width = 12f * size, DefaultColor = new Color(Glow, 0.35f), Material = GohanFxKit.Additive(), JointMode = Line2D.LineJointMode.Round };
        var core = new Line2D { Points = pts, Width = 3f * size, DefaultColor = Core, Material = GohanFxKit.Additive(), JointMode = Line2D.LineJointMode.Round };
        root.AddChild(glow);
        root.AddChild(core);
        foreach (var line in new[] { glow, core })
        {
            var tw = line.CreateTween();
            tw.TweenInterval(0.05f);
            tw.TweenProperty(line, "modulate:a", 0.15f, 0.02f);
            tw.TweenProperty(line, "modulate:a", 1f, 0.02f);
            tw.TweenProperty(line, "modulate:a", 0f, 0.12f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        }
    }

    // 一缕热气：细线左右摆着往上飘，淡入淡出。
    private static void Wisp(Node2D root, Vector2 start, float delay, float height)
    {
        var line = new Line2D { Width = 5f, DefaultColor = new Color(1f, 0.96f, 0.9f, 0f), BeginCapMode = Line2D.LineCapMode.Round, EndCapMode = Line2D.LineCapMode.Round };
        root.AddChild(line);
        var phase = (float)GD.RandRange(0, Mathf.Tau);
        var tw = line.CreateTween();
        tw.TweenInterval(delay);
        tw.TweenMethod(Callable.From<float>(t =>
        {
            var pts = new Vector2[10];
            for (var i = 0; i < pts.Length; i++)
            {
                var k = (float)i / (pts.Length - 1);
                pts[i] = start + new Vector2(Mathf.Sin(k * 4f + phase + t * 5f) * 9f, -k * 70f - t * height * 0.6f);
            }

            line.Points = pts;
            line.DefaultColor = new Color(1f, 0.96f, 0.9f, 0.4f * Mathf.Sin(t * Mathf.Pi));
        }), 0f, 1f, 1.5f);
    }

    private static Sprite2D Dot(Node2D parent, Texture2D texture, Color color, float alpha, float scale)
    {
        var dot = new Sprite2D { Texture = texture, Material = GohanFxKit.Additive(), Modulate = new Color(color, alpha), Scale = Vector2.One * scale };
        parent.AddChild(dot);
        return dot;
    }
}
