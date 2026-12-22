using Godot;

namespace GohanMod.GohanCode.Fx;

/// <summary>琪琪的饭（照搬卡卡罗特）：头顶弹出一碗冒热气的白米饭，晃一下后淡掉。</summary>
public static class GohanMealFx
{
    public static void Play(Sprite2D model)
    {
        if (model.GetParent() is not Node2D layer)
        {
            return;
        }

        var size = model.GetRect().Size * model.GlobalScale.Abs();
        var facing = GohanFxKit.FacingSign(model);
        Play(layer, model.ToGlobal(model.GetRect().GetCenter()) + new Vector2(facing * size.X * 0.05f, -size.Y * 0.62f));
    }

    public static void Play(Node layer, Vector2 at)
    {
        var holder = new Node2D { ZIndex = 40 };
        layer.AddChild(holder);
        holder.GlobalPosition = at;
        holder.GlobalScale = Vector2.One;
        GohanFxKit.FreeLater(holder, 1.8f);
        holder.Scale = Vector2.Zero;

        var ink = new Color(0.2f, 0.2f, 0.25f);
        var bowl = new Vector2[13];
        for (var i = 0; i < bowl.Length; i++)
        {
            var a = Mathf.Pi * i / (bowl.Length - 1);
            bowl[i] = new Vector2(Mathf.Cos(a) * 32f, Mathf.Sin(a) * 24f);
        }

        holder.AddChild(new Polygon2D { Polygon = Ellipse(26f, 0.75f), Color = Colors.White, Position = new Vector2(0f, -2f) });
        holder.AddChild(new Line2D { Points = Ellipse(26f, 0.75f), Width = 2.5f, DefaultColor = new Color(0.55f, 0.52f, 0.45f), Closed = true, Position = new Vector2(0f, -2f) });
        holder.AddChild(new Polygon2D { Polygon = bowl, Color = new Color(0.97f, 0.96f, 0.93f) });
        holder.AddChild(new Line2D { Points = bowl, Width = 3f, DefaultColor = ink });
        holder.AddChild(new Line2D { Points = new[] { new Vector2(-30f, 6f), new Vector2(30f, 6f) }, Width = 4f, DefaultColor = new Color(0.25f, 0.45f, 0.8f) });
        holder.AddChild(new Line2D { Points = new[] { new Vector2(-33f, 0f), new Vector2(33f, 0f) }, Width = 3f, DefaultColor = ink });

        for (var s = 0; s < 3; s++)
        {
            var steam = new Line2D { Width = 4f, DefaultColor = new Color(1f, 1f, 1f, 0f), BeginCapMode = Line2D.LineCapMode.Round, EndCapMode = Line2D.LineCapMode.Round };
            holder.AddChild(steam);
            var x0 = (s - 1) * 15f;
            var phase = s * 1.7f;
            var st = steam.CreateTween();
            st.TweenInterval(0.15f + s * 0.12f);
            st.TweenMethod(Callable.From<float>(t =>
            {
                var pts = new Vector2[8];
                for (var i = 0; i < pts.Length; i++)
                {
                    var k = (float)i / (pts.Length - 1);
                    pts[i] = new Vector2(x0 + Mathf.Sin(k * 5f + phase + t * 6f) * 5f, -18f - k * 34f - t * 16f);
                }

                steam.Points = pts;
                steam.DefaultColor = new Color(1f, 1f, 1f, 0.75f * Mathf.Sin(t * Mathf.Pi));
            }), 0f, 1f, 1.1f);
        }

        var tw = holder.CreateTween();
        tw.TweenProperty(holder, "scale", Vector2.One * 1.35f, 0.18f).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        tw.TweenProperty(holder, "rotation", 0.08f, 0.15f).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        tw.TweenProperty(holder, "rotation", -0.06f, 0.2f).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        tw.TweenProperty(holder, "rotation", 0f, 0.15f).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        tw.TweenInterval(0.6f);
        tw.TweenProperty(holder, "modulate:a", 0f, 0.3f);
    }

    private static Vector2[] Ellipse(float radius, float squash)
    {
        var pts = new Vector2[20];
        for (var i = 0; i < pts.Length; i++)
        {
            var a = i * Mathf.Tau / pts.Length;
            pts[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a) * squash) * radius;
        }

        return pts;
    }
}
