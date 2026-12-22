using Godot;

namespace GohanMod.GohanCode.Fx;

/// <summary>
/// 筋斗云（照搬卡卡罗特）：手绘卡通的小黄云带拖尾，停在脚边身后慢慢游；能力没了就淡出删掉。
/// </summary>
public sealed partial class GohanNimbusFx : Node2D
{
    private const string NodeName = "GohanNimbusFx";
    private const float PollSeconds = 0.3f;

    private Sprite2D _model;
    private Func<bool> _active;
    private Node2D _body;
    private Line2D _tail;
    private readonly List<Vector2> _trail = new();
    private float _time;
    private float _poll;
    private bool _leaving;
    private bool _placed;

    public static void Ensure(Sprite2D model, Func<bool> active)
    {
        if (model.GetParent() is not Node2D layer
            || (layer.GetNodeOrNull(NodeName) is GohanNimbusFx existing && !existing._leaving))
        {
            return;
        }

        var fx = new GohanNimbusFx { Name = NodeName, _model = model, _active = active };
        layer.AddChild(fx);
        // 云在身后：负 z 会被战斗背景盖住，所以同层排到立绘前面。
        fx.ZIndex = model.ZIndex;
        layer.MoveChild(fx, model.GetIndex());
    }

    public override void _Ready()
    {
        _body = new Node2D();
        AddChild(_body);
        GlobalScale = Vector2.One;
        var k = BodySize().Y / 360f;
        var outline = new Color(0.62f, 0.38f, 0.06f);
        var fill = new Color(1f, 0.8f, 0.22f);
        var light = new Color(1f, 0.95f, 0.62f);
        (float X, float Y, float R)[] blobs =
        {
            (-30f, 5f, 14f), (-14f, -4f, 18f), (6f, -8f, 20f), (26f, -1f, 15f), (40f, 6f, 10f), (-4f, 7f, 17f), (18f, 9f, 13f),
        };

        _tail = new Line2D
        {
            Width = 22f * k,
            WidthCurve = new Curve(),
            Gradient = new Gradient { Offsets = new[] { 0f, 1f }, Colors = new[] { fill, fill with { A = 0f } } },
            BeginCapMode = Line2D.LineCapMode.Round,
        };
        _tail.WidthCurve.AddPoint(new Vector2(0f, 1f));
        _tail.WidthCurve.AddPoint(new Vector2(1f, 0.1f));
        AddChild(_tail);
        MoveChild(_tail, 0);

        foreach (var (x, y, r) in blobs)
        {
            _body.AddChild(new Polygon2D { Polygon = Disc((r + 3f) * k), Color = outline, Position = new Vector2(x, y) * k });
        }

        foreach (var (x, y, r) in blobs)
        {
            _body.AddChild(new Polygon2D { Polygon = Disc(r * k), Color = fill, Position = new Vector2(x, y) * k });
        }

        foreach (var (x, y, r) in blobs)
        {
            if (y < 0f)
            {
                _body.AddChild(new Polygon2D { Polygon = Disc(r * 0.7f * k, 0.45f), Color = light, Position = new Vector2(x - r * 0.1f, y - r * 0.4f) * k });
            }
        }

        Modulate = new Color(1f, 1f, 1f, 0f);
        CreateTween().TweenProperty(this, "modulate:a", 1f, 0.3f);
    }

    public override void _Process(double delta)
    {
        if (!GodotObject.IsInstanceValid(_model))
        {
            QueueFree();
            return;
        }

        var dt = (float)delta;
        _time += dt;
        _poll -= dt;
        if (!_leaving && _poll <= 0f)
        {
            _poll = PollSeconds;
            if (!_active())
            {
                _leaving = true;
                Name = NodeName + "_Leaving";
                var tw = CreateTween();
                tw.TweenProperty(this, "modulate:a", 0f, 0.35f);
                tw.TweenCallback(Callable.From(QueueFree));
            }
        }

        var spot = Spot();
        if (!_placed)
        {
            GlobalPosition = spot + new Vector2(0f, -BodySize().Y * 0.6f);
            _placed = true;
        }

        GlobalPosition = GlobalPosition.Lerp(spot, 1f - Mathf.Exp(-dt * 5f));
        _body.Rotation = Mathf.Sin(_time * 1.3f) * 0.05f;

        _trail.Insert(0, GlobalPosition + new Vector2(0f, 4f));
        if (_trail.Count > 14)
        {
            _trail.RemoveAt(_trail.Count - 1);
        }

        var pts = new Vector2[_trail.Count];
        for (var i = 0; i < pts.Length; i++)
        {
            pts[i] = _trail[i] - GlobalPosition;
        }

        _tail.Points = pts;
    }

    private Vector2 BodySize() => _model.GetRect().Size * _model.GlobalScale.Abs();

    // 停在脚边身后，贴着地皮小幅来回游、轻轻浮；两个频率错开，看着不机械。
    private Vector2 Spot()
    {
        var size = BodySize();
        var center = _model.ToGlobal(_model.GetRect().GetCenter());
        var facing = GohanFxKit.FacingSign(_model);
        var sway = Mathf.Sin(_time * 0.8f) * 0.08f + Mathf.Sin(_time * 1.9f) * 0.02f;
        return center + new Vector2(-facing * size.X * (0.34f + sway), size.Y * 0.47f - size.Y * (0.05f + Mathf.Sin(_time * 1.3f) * 0.015f));
    }

    private static Vector2[] Disc(float radius, float squash = 1f)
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
