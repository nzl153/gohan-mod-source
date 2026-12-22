using Godot;

namespace GohanMod.GohanCode.Presentation;

/// <summary>
/// 魔贯光杀炮蓄力：保持两指抵额的姿势直到下回合发射，期间指尖聚着一团黄光，
/// 身边不停窜紫色闪电，气焰每隔一会儿再爆一次。
/// </summary>
public sealed partial class GohanBeamChargeHold : Node2D
{
    private const string NodeName = "GohanBeamChargeHold";
    private const float AuraInterval = 1.1f;
    private const float BoltInterval = 0.09f;

    private GohanPresenter _presenter;
    private Sprite2D _glow;
    private readonly RandomNumberGenerator _rng = new();
    private float _time;
    private float _auraTimer;
    private float _boltTimer;
    private float _pressureTimer;

    public static void Begin(GohanPresenter presenter, Texture2D glowTexture)
    {
        if (presenter.GetParent() is not Node2D anchor)
        {
            return;
        }

        anchor.GetNodeOrNull<GohanBeamChargeHold>(NodeName)?.QueueFree();
        var hold = new GohanBeamChargeHold { Name = NodeName, _presenter = presenter, ZIndex = 31 };
        hold._glow = new Sprite2D { Texture = glowTexture, Modulate = new Color(1f, 0.85f, 0.25f, 0f) };
        hold.AddChild(hold._glow);
        anchor.AddChild(hold);
        hold.GlobalScale = Vector2.One;
        presenter.HoldPoseUntilReleased("beam_charge");
        presenter.Aura(GohanAuraPlayback.Charge);
    }

    public override void _Process(double delta)
    {
        if (!GodotObject.IsInstanceValid(_presenter) || !_presenter.IsHoldingPose || _presenter.Creature?.IsDead != false)
        {
            QueueFree();
            return;
        }

        var dt = (float)delta;
        _time += dt;
        var model = _presenter.Model;
        var size = model.GetRect().Size * model.GlobalScale.Abs();
        var center = model.ToGlobal(model.GetRect().GetCenter());
        _glow.GlobalPosition = model.ToGlobal(model.GetRect().GetCenter() + FingertipOffset(model));
        var pulse = 0.5f + 0.5f * Mathf.Sin(_time * 9f);
        var beast = _presenter.ShownKey == "13_beast";
        _glow.Scale = Vector2.One * (0.22f + 0.08f * pulse + Mathf.Min(_time, 1f) * 0.1f) * (beast ? 1.5f : 1f);
        _glow.Modulate = beast
            ? new Color(0.7f + 0.15f * pulse, 0.4f, 1f, Mathf.Min(1f, _time * 4f))
            : new Color(1f, 0.85f + 0.1f * pulse, 0.3f, Mathf.Min(1f, _time * 4f) * (0.75f + 0.25f * pulse));
        if (beast)
        {
            _pressureTimer -= dt;
            if (_pressureTimer <= 0f && GetParent() is Node2D layer)
            {
                _pressureTimer = 0.8f;
                GohanSfx.Play(this, "beast_pulse", -14f);
                GohanMod.GohanCode.Fx.GohanStoryFx.BeastPressure(layer, model, center + new Vector2(0f, size.Y * 0.47f), center, size);
            }
        }

        _auraTimer += dt;
        if (_auraTimer >= AuraInterval)
        {
            _auraTimer = 0f;
            _presenter.Aura(GohanAuraPlayback.Charge);
        }

        _boltTimer += dt;
        if (_boltTimer >= (_presenter.ShownKey == "13_beast" ? BoltInterval * 0.55f : BoltInterval))
        {
            _boltTimer = 0f;
            SpawnBolt(center, size);
        }
    }

    // 两指抵太阳穴的指尖位置（627 画布、以中心为原点），按每个形态的 beam_charge 立绘量出来的。
    internal static Vector2 FingertipOffset(string formKey) => formKey switch
    {
        "01_namek" => new Vector2(-8f, -78f),
        "02_cell_base" or "03_cell_ss1" or "04_cell_ss2" => new Vector2(-19f, -135f),
        "05_highschool" or "06_highschool_ss1" => new Vector2(-49f, -225f),
        "07_saiyaman" => new Vector2(-47f, -210f),
        "08_super_train" or "09_super_train_ss1" => new Vector2(-12f, -230f),
        "10_scholar" or "11_scholar_ss1" => new Vector2(-10f, -223f),
        "12_ultimate_orange" or "12_ultimate_purple" => new Vector2(2f, -233f),
        "13_beast" => new Vector2(-5f, -143f),
        _ => new Vector2(-7f, -248f),
    };

    private Vector2 FingertipOffset(Sprite2D model)
    {
        var offset = FingertipOffset(_presenter.ShownKey);
        if (model.FlipH)
        {
            offset.X = -offset.X;
        }

        return offset;
    }

    private void SpawnBolt(Vector2 center, Vector2 size)
    {
        var a = _rng.RandfRange(0f, Mathf.Tau);
        var start = center + new Vector2(Mathf.Cos(a) * size.X * 0.3f, Mathf.Sin(a) * size.Y * 0.42f);
        var dir = new Vector2(_rng.RandfRange(-1f, 1f), _rng.RandfRange(-1f, 1f)).Normalized();
        var length = size.Y * _rng.RandfRange(0.12f, 0.24f);
        var points = new Vector2[6];
        for (var i = 0; i < points.Length; i++)
        {
            var t = i / (float)(points.Length - 1);
            var jitter = i == 0 || i == points.Length - 1 ? 0f : _rng.RandfRange(-1f, 1f) * length * 0.18f;
            points[i] = start + dir * length * t + dir.Orthogonal() * jitter;
            points[i] = ToLocal(points[i]);
        }

        var glowColor = new Color(0.62f, 0.25f, 1f, 0.55f);
        var coreColor = new Color(0.95f, 0.85f, 1f);
        var glow = new Line2D { Points = points, Width = 7f, DefaultColor = glowColor, JointMode = Line2D.LineJointMode.Round };
        var core = new Line2D { Points = points, Width = 2.2f, DefaultColor = coreColor, JointMode = Line2D.LineJointMode.Round };
        AddChild(glow);
        AddChild(core);
        foreach (var line in new[] { glow, core })
        {
            var tw = line.CreateTween();
            tw.TweenProperty(line, "modulate:a", 0f, 0.14f).SetDelay(0.04f);
            tw.TweenCallback(Callable.From(line.QueueFree));
        }
    }
}
