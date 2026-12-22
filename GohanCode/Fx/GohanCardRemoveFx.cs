using Godot;

namespace GohanMod.GohanCode.Fx;

// 删牌：卡面上跳两下白色电弧、整张泛白，随后碎成白色碎片炸开往下落。
// 原版在特效开始 0.4 秒后移除卡牌节点，卡面上的变化都赶在那之前做完。
public static class GohanCardRemoveFx
{
    private static readonly Color Shard = new(0.96f, 0.95f, 1f);
    private static readonly Color Edge = new(0.78f, 0.74f, 0.9f);

    private const float Charge = 0.25f;

    // size 是卡面在屏幕上的尺寸。
    public static void Play(Node parent, CanvasItem card, Vector2 center, float rotation, Vector2 size)
    {
        var root = new Node2D { ZIndex = 5 };
        parent.AddChild(root);
        root.GlobalPosition = center;
        root.Rotation = rotation;

        var angle = (float)GD.RandRange(0, Mathf.Pi);
        GohanRestSiteFx.Bolt(root, angle, 1f);
        root.GetTree().CreateTimer(0.12f).Timeout += () =>
        {
            if (GodotObject.IsInstanceValid(root))
            {
                GohanRestSiteFx.Bolt(root, angle + Mathf.Pi * 0.45f, 1.1f);
            }
        };

        if (GodotObject.IsInstanceValid(card))
        {
            var ct = card.CreateTween();
            ct.TweenProperty(card, "modulate", new Color(1.45f, 1.42f, 1.55f), Charge).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
            ct.TweenProperty(card, "modulate:a", 0f, 0.06f);
        }

        root.GetTree().CreateTimer(Charge).Timeout += () =>
        {
            if (GodotObject.IsInstanceValid(root))
            {
                Shatter(root, size);
            }
        };

        GohanFxKit.FreeLater(root, Charge + 1.4f);
    }

    // 碎片：按卡面网格打散成大小不一的三角，炸开的同时就开始受重力下落、打转、淡掉。
    private static void Shatter(Node2D root, Vector2 size)
    {
        const int cols = 4;
        const int rows = 6;
        var cell = new Vector2(size.X / cols, size.Y / rows);
        for (var x = 0; x < cols; x++)
        {
            for (var y = 0; y < rows; y++)
            {
                var at = new Vector2((x + (float)GD.RandRange(0.2, 0.8)) * cell.X - size.X / 2f, (y + (float)GD.RandRange(0.2, 0.8)) * cell.Y - size.Y / 2f);
                var r = cell * (float)GD.RandRange(0.25, 0.55);
                var spin = (float)GD.RandRange(0, Mathf.Tau);
                var pts = new[] { Vector2.FromAngle(spin) * r, Vector2.FromAngle(spin + 2.2f) * r * 0.8f, Vector2.FromAngle(spin + 4.1f) * r * 0.9f };
                var tint = (x + y) % 3 == 0 ? Edge : Shard;
                var piece = new Polygon2D { Polygon = pts, Color = new Color(tint, (float)GD.RandRange(0.6, 0.9)), Position = at };
                root.AddChild(piece);

                var v = at.Normalized() * (float)GD.RandRange(120, 300) + new Vector2((float)GD.RandRange(-40, 40), -(float)GD.RandRange(60, 160));
                var life = (float)GD.RandRange(0.5, 0.8);
                var turn = (float)GD.RandRange(-6, 6);
                var tw = piece.CreateTween().SetParallel(true);
                tw.TweenMethod(Callable.From<float>(t =>
                {
                    if (GodotObject.IsInstanceValid(piece))
                    {
                        piece.Position = at + v * t + new Vector2(0f, 900f * t * t);
                        piece.Rotation = turn * t;
                    }
                }), 0f, life, life);
                tw.TweenProperty(piece, "modulate:a", 0f, life * 0.55f).SetDelay(life * 0.45f);
            }
        }

        var ring = new Sprite2D { Texture = GohanFxKit.Ring, Material = GohanFxKit.Additive(), Modulate = new Color(Shard, 0.5f), Scale = Vector2.One * size.Y / 128f * 0.7f };
        root.AddChild(ring);
        var rt = ring.CreateTween().SetParallel(true);
        rt.TweenProperty(ring, "scale", ring.Scale * 1.6f, 0.3f).SetTrans(Tween.TransitionType.Expo).SetEase(Tween.EaseType.Out);
        rt.TweenProperty(ring, "modulate:a", 0f, 0.3f);
    }
}
