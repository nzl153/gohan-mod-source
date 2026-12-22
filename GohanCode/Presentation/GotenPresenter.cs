using Godot;
using GohanMod.GohanCode.Powers;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace GohanMod.GohanCode.Presentation;

/// <summary>悟天的姿势：攻击前冲、掉血受击、倒地，只读状态。</summary>
public partial class GotenPresenter : Node
{
    public const string NodeName = "GotenPresenter";
    private const string Root = "res://Gohan/Images/Combat/goten/";

    private Creature _goten;
    private Sprite2D _sprite;
    private Vector2 _rest;
    private int _lastHp;
    private int _poseSerial;
    private bool _down;
    private Tween _motion;
    private Tween _breath;
    private Vector2 _restScale;

    public static void Attach(NCreature node, Creature goten)
    {
        var sprite = Pets.GotenPet.FindSprite(node);
        if (sprite == null || node.Visuals.GetNodeOrNull(NodeName) != null)
        {
            return;
        }

        var presenter = new GotenPresenter { Name = NodeName, _goten = goten, _sprite = sprite, _rest = sprite.Position, _restScale = sprite.Scale, _lastHp = goten.CurrentHp };
        node.Visuals.AddChild(presenter);
    }

    public static GotenPresenter Find(NCreature node) => node?.Visuals?.GetNodeOrNull<GotenPresenter>(NodeName);

    private bool IsSuperSaiyan => _goten.HasPower<GotenSuperSaiyanPower>();

    private Texture2D Pose(string pose) =>
        ResourceLoader.Load<Texture2D>($"{Root}{(IsSuperSaiyan && pose != "down" ? "ss_" : "")}{pose}.png");

    public override void _Process(double delta)
    {
        if (!GodotObject.IsInstanceValid(_sprite) || _goten == null || _down)
        {
            return;
        }

        if (_goten.IsDead)
        {
            _down = true;
            _motion?.Kill();
            _breath?.Kill();
            _sprite.Scale = _restScale;
            _sprite.Texture = Pose("down");
            _sprite.Position = _rest;
            return;
        }

        if (_goten.CurrentHp < _lastHp)
        {
            HoldPose("hurt", 0.4f);
            _motion?.Kill();
            _motion = CreateTween();
            _motion.TweenProperty(_sprite, "position", _rest + new Vector2(-14f, 0f), 0.05f);
            _motion.TweenProperty(_sprite, "position", _rest, 0.2f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        }

        _lastHp = _goten.CurrentHp;
    }

    /// <summary>落地回弹结束后再开始呼吸，免得和落地的缩放抢。</summary>
    public void StartBreathing()
    {
        if (!_down && _breath == null && GodotObject.IsInstanceValid(_sprite))
        {
            _breath = Fx.GohanEnemyFx.Breathe(_sprite, 0.7f);
        }
    }

    public void PlayAttack()
    {
        if (_down)
        {
            return;
        }

        HoldPose("attack", 0.5f);
        _motion?.Kill();
        _motion = CreateTween();
        _motion.TweenProperty(_sprite, "position", _rest + new Vector2(-10f, 0f), 0.06f);
        _motion.TweenProperty(_sprite, "position", _rest + new Vector2(70f, 0f), 0.08f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        _motion.TweenInterval(0.14f);
        _motion.TweenProperty(_sprite, "position", _rest, 0.22f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.InOut);
    }

    private void HoldPose(string pose, float seconds)
    {
        var tex = Pose(pose);
        if (tex == null)
        {
            return;
        }

        _sprite.Texture = tex;
        var serial = ++_poseSerial;
        GetTree().CreateTimer(seconds).Timeout += () =>
        {
            if (serial == _poseSerial && GodotObject.IsInstanceValid(_sprite) && !_down)
            {
                _sprite.Texture = Pose("stand");
            }
        };
    }
}
