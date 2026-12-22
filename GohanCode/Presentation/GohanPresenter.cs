using Godot;
using GohanMod.GohanCode.Fx;
using GohanMod.GohanCode.Powers;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Screens.Overlays;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;

namespace GohanMod.GohanCode.Presentation;

/// <summary>
/// 挂在悟饭 Visuals 下的表现节点：每帧对一下当前形态，变了就换立绘（升级形态播变身）；
/// 姿势、前冲、受击、呼吸都在这里，状态只存在节点自己身上。
/// </summary>
public sealed partial class GohanPresenter : Node2D
{
    public const string NodeName = "GohanPresenter";
    private const float SuitOffGraceSeconds = 2f;
    private const string TransformSfx = "res://Gohan/Audio/sfx/sfx_transform_ssj_a.ogg";

    private Tween _action;
    private Tween _idle;
    private string _shownKey;
    private string _heldPose;

    internal bool IsHoldingPose => _heldPose != null;
    internal string ShownKey => _shownKey;
    private int _poseSerial;
    private bool _shownDead;
    private bool _combatSeen;
    private bool _combatEnded;
    private bool _fxCleared;
    private float _suitOffWait;
    private bool _suitOffForTransform;
    private readonly HashSet<Node> _engineNodes = [];

    public Creature Creature { get; private set; }
    public Sprite2D Model { get; private set; }

    public void Init(Creature creature, Sprite2D model)
    {
        Creature = creature;
        Model = model;
        foreach (var child in model.GetParent().GetChildren())
        {
            _engineNodes.Add(child);
        }
    }

    public override void _Process(double delta)
    {
        if (!GodotObject.IsInstanceValid(Model) || Creature == null)
        {
            return;
        }

        // 帝皇蝎会把 %Visuals 的 Scale.X 翻成负数来转身，我们的立绘是它的兄弟节点，跟着它翻。
        if (GetParent()?.GetNodeOrNull<Node2D>("Visuals") is { } body && Model.FlipH != body.Scale.X < 0f)
        {
            Model.FlipH = body.Scale.X < 0f;
        }

        if (CombatManager.Instance.IsInProgress)
        {
            _combatSeen = true;
        }
        else if (_combatSeen && !_combatEnded)
        {
            _combatEnded = true;
            // 蓄力姿势挂着时战斗被毒之类结束，没有攻击牌的复原定时器，手动回站姿
            if (_heldPose != null && !Creature.IsDead)
            {
                Crossfade(GohanFormVisuals.Load(_shownKey, "stand"), 0.1f);
            }
            ReleaseHeldPose();
        }

        // 击杀那一下的特效照常播完，等奖励 / 选牌 / 结算界面真盖上来再收。
        if (_combatEnded && !_fxCleared && NOverlayStack.Instance?.Peek() != null)
        {
            ClearFx();
        }

        // 打完那一刻形态能力会被清掉，奖励界面弹出前别再换回成人立绘。
        if (Creature.IsDead != _shownDead || (!_combatEnded && !Creature.IsDead && GohanFormVisuals.ResolveFormKey(Creature) != _shownKey))
        {
            if (Creature.IsDead || !WaitBeforeSuitOff((float)delta))
            {
                Refresh(animate: true);
            }
        }
        else
        {
            _suitOffWait = 0f;
        }

        if (Creature.IsAlive && Creature.HasPower<GohanNimbusCloudPower>())
        {
            GohanNimbusFx.Ensure(Model, () => Creature.IsAlive && Creature.HasPower<GohanNimbusCloudPower>());
        }
    }

    // 战斗结束后界面盖上来：身上挂着的特效快速淡掉，免得盖在奖励 / 选牌界面上。
    private void ClearFx()
    {
        _fxCleared = true;
        FinishTransform();
        GohanAuraVfx.Stop(Model);
        GohanRainFx.Set(Model, false);
        foreach (var node in GetParent().GetChildren())
        {
            if (node != this && !_engineNodes.Contains(node))
            {
                FadeOut(node);
            }
        }

        foreach (var node in GetChildren())
        {
            FadeOut(node);
        }
    }

    private static void FadeOut(Node node)
    {
        if (node is CanvasItem item and not AudioStreamPlayer2D)
        {
            item.CreateTween().TweenProperty(item, "modulate:a", 0f, 0.15f).Finished += item.QueueFree;
        }
    }

    private void PlaySuitBurst()
    {
        if (GetParent() is Node2D layer && GodotObject.IsInstanceValid(Model))
        {
            GohanStoryFx.SuitBurst(layer, Model, Model.ToGlobal(Model.GetRect().GetCenter()), Model.GetRect().Size * Model.GlobalScale.Abs());
            GohanSfx.Play(this, "fear_break", -8f);
        }
    }

    /// <summary>变身前脱赛亚超人装时调用：脱装后先别切回原版立绘，等新形态挂上直接从赛亚超人播。</summary>
    internal void ExpectTransformAfterSuitOff()
    {
        _suitOffForTransform = true;
        _suitOffWait = 0f;
    }

    // 挨打掉装立即播；变身牌脱装最多等 SuitOffGraceSeconds，等到新形态就直接变。
    private bool WaitBeforeSuitOff(float delta)
    {
        var newKey = GohanFormVisuals.ResolveFormKey(Creature);
        if (!_suitOffForTransform || !GohanFormVisuals.IsSaiyaman(_shownKey) || GohanFormVisuals.IsSaiyaman(newKey)
            || GohanFormVisuals.IsFuture(newKey)
            || GohanFormVisuals.ResolveAuraForm(newKey) > GohanFormVisuals.ResolveAuraForm(_shownKey))
        {
            _suitOffForTransform = false;
            _suitOffWait = 0f;
            return false;
        }

        _suitOffWait += delta;
        if (_suitOffWait < SuitOffGraceSeconds)
        {
            return true;
        }

        _suitOffForTransform = false;
        return false;
    }

    private Vector2 RestPosition => GohanFormVisuals.AlivePositionFor(_shownKey);
    private Vector2 RestScale => GohanFormVisuals.AliveScaleFor(_shownKey);

    public void RefreshNow() => Refresh(animate: false);

    private void Refresh(bool animate)
    {
        if (Creature.IsDead)
        {
            FinishTransform();
            _shownDead = true;
            KillMotion();
            GohanAuraVfx.Stop(Model);
            GohanRainFx.Set(Model, false);
            Model.Texture = ResourceLoader.Load<Texture2D>(GohanFormVisuals.ResolveDeathPath(Creature));
            Model.Position = GohanFormVisuals.DeadPosition;
            Model.Scale = GohanFormVisuals.DeadScale;
            return;
        }

        var oldKey = _shownKey;
        var newKey = GohanFormVisuals.ResolveFormKey(Creature);
        _shownDead = false;
        _shownKey = newKey;
        _poseSerial++;
        GohanRainFx.Set(Model, newKey == GohanFormVisuals.LastHopeKey);

        var oldForm = oldKey == null ? GohanAuraForm.Base : GohanFormVisuals.ResolveAuraForm(oldKey);
        var newForm = GohanFormVisuals.ResolveAuraForm(newKey);
        var enteringFuture = GohanFormVisuals.IsFuture(newKey) && !GohanFormVisuals.IsFuture(oldKey);
        // 赛亚超人装被撑爆（变身）或打爆：碎布四散。
        var suitBurst = animate && oldKey != null && GohanFormVisuals.IsSaiyaman(oldKey) && !GohanFormVisuals.IsSaiyaman(newKey);
        if (animate && oldKey != null && (newForm > oldForm || enteringFuture))
        {
            PlayTransform(oldKey, newKey, newForm, suitBurst);
            return;
        }

        if (suitBurst)
        {
            PlaySuitBurst();
        }

        FinishTransform();
        KillMotion();
        var stand = GohanFormVisuals.Load(newKey, "stand");
        if (animate && oldKey != null)
        {
            Crossfade(stand, 0.18f);
        }
        else
        {
            Model.Texture = stand;
        }

        Model.Position = RestPosition;
        Model.Scale = RestScale;
        Model.Rotation = 0f;
        StartIdle();
        GohanAuraVfx.NotifyFormChangedDeferred(Model, Creature);
    }

    // 升级形态（黑发→超一、超一→超二……）才播变身：下沉、发色闪、白闪爆开、定住新形态的变身姿势。
    private void PlayTransform(string oldKey, string newKey, GohanAuraForm newForm, bool suitBurst)
    {
        KillMotion();
        var tint = GohanAuraConfig.GetPalette(newForm).Primary;
        var fx = GohanTransformFx.Begin(
            Model,
            RestPosition,
            RestScale,
            GohanFormVisuals.Load(oldKey, "stand"),
            GohanFormVisuals.Load(oldKey, "transform"),
            newForm == GohanAuraForm.Ultimate,
            tint);
        if (fx == null)
        {
            Model.Texture = GohanFormVisuals.Load(newKey, "stand");
            return;
        }

        fx.SetTarget(GohanFormVisuals.Load(newKey, "stand"), GohanFormVisuals.Load(newKey, "transform"), tint);
        GohanAuraVfx.TryPlay(Model, Creature, GohanAuraPlayback.Transform, newForm);
        PlaySfx(TransformSfx, -4f);
        fx.Flashed += () =>
        {
            if (suitBurst)
            {
                PlaySuitBurst();
            }

            GohanCombatPresentation.PlayImpactFeedback(ShakeStrength.Medium, ShakeDuration.Short, hitStop: false);
            GohanAuraVfx.NotifyFormChangedDeferred(Model, Creature);
        };
        fx.Finished += _ =>
        {
            if (GodotObject.IsInstanceValid(Model))
            {
                StartIdle();
                GohanAuraVfx.NotifyFormChangedDeferred(Model, Creature);
            }
        };
    }

    private void FinishTransform() =>
        Model.GetParent()?.GetNodeOrNull<GohanTransformFx>(GohanTransformFx.NodeName)?.FinishNow();

    /// <summary>临时换成当前形态的某个姿势，到时间换回站姿；后来的姿势会让前一个的复原作废。</summary>
    public void HoldPose(string pose, float seconds)
    {
        if (Creature.IsDead || _shownKey == null)
        {
            return;
        }

        FinishTransform();
        var tex = GohanFormVisuals.Load(_shownKey, pose);
        if (tex == null)
        {
            return;
        }

        Crossfade(tex, 0.1f);
        var serial = ++_poseSerial;
        GetTree().CreateTimer(seconds).Timeout += () =>
        {
            if (serial == _poseSerial && GodotObject.IsInstanceValid(Model) && !Creature.IsDead)
            {
                Crossfade(GohanFormVisuals.Load(_shownKey, _heldPose ?? "stand"), 0.1f);
            }
        };
    }

    // 保持某个姿势直到 ReleaseHeldPose（魔贯光杀炮蓄力到下回合）；中途受击会回到这个姿势而不是站姿。
    internal void HoldPoseUntilReleased(string pose)
    {
        _heldPose = pose;
        HoldPose(pose, 0.01f);
    }

    internal void ReleaseHeldPose() => _heldPose = null;

    internal void Aura(GohanAuraPlayback playback) =>
        GohanAuraVfx.TryPlay(Model, Creature, playback, GohanFormVisuals.ResolveAuraForm(_shownKey));

    public void Lunge(int repeats)
    {
        BeginAction();
        var rest = RestPosition;
        var scale = RestScale;
        var dir = Model.FlipH ? -1f : 1f;
        var anticipate = rest - new Vector2(12f * dir, 0f);
        var strike = rest + new Vector2(46f * dir, 0f);
        for (var i = 0; i < Math.Clamp(repeats, 1, 5); i++)
        {
            _action.TweenProperty(Model, "position", anticipate, 0.06f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
            _action.Parallel().TweenProperty(Model, "scale", new Vector2(scale.X * 1.04f, scale.Y * 0.95f), 0.06f);
            _action.TweenProperty(Model, "position", strike, 0.05f).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
            _action.Parallel().TweenProperty(Model, "scale", new Vector2(scale.X * 1.06f, scale.Y * 0.97f), 0.05f);
            _action.TweenProperty(Model, "position", rest, 0.10f).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
            _action.Parallel().TweenProperty(Model, "scale", scale, 0.10f);
        }
    }

    public void Recoil()
    {
        BeginAction();
        var rest = RestPosition;
        var scale = RestScale;
        _action.TweenProperty(Model, "position", rest + new Vector2(Model.FlipH ? 18f : -18f, 0f), 0.06f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        _action.Parallel().TweenProperty(Model, "scale", scale * 0.975f, 0.06f);
        _action.TweenProperty(Model, "position", rest, 0.095f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.InOut);
        _action.Parallel().TweenProperty(Model, "scale", scale, 0.095f);
    }

    private void BeginAction()
    {
        FinishTransform();
        KillMotion();
        Model.Position = RestPosition;
        Model.Scale = RestScale;
        _action = Model.CreateTween();
        _action.Finished += StartIdle;
    }

    private void KillMotion()
    {
        if (_action != null && GodotObject.IsInstanceValid(_action))
        {
            _action.Kill();
        }

        if (_idle != null && GodotObject.IsInstanceValid(_idle))
        {
            _idle.Kill();
        }

        _action = null;
        _idle = null;
    }

    private void StartIdle()
    {
        if (!GodotObject.IsInstanceValid(Model) || Creature.IsDead)
        {
            return;
        }

        if (_idle != null && GodotObject.IsInstanceValid(_idle))
        {
            _idle.Kill();
        }

        var rest = RestPosition;
        var scale = RestScale;
        Model.Position = rest;
        Model.Scale = scale;
        _idle = Model.CreateTween().SetLoops();
        _idle.TweenProperty(Model, "position:y", rest.Y - 2f, 1.5f).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        _idle.Parallel().TweenProperty(Model, "scale", scale * 1.013f, 1.5f).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        _idle.TweenProperty(Model, "position:y", rest.Y, 1.5f).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        _idle.Parallel().TweenProperty(Model, "scale", scale, 1.5f).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
    }

    private void Crossfade(Texture2D next, float seconds)
    {
        var old = Model.Texture;
        if (next == null || old == next)
        {
            return;
        }

        Model.GetNodeOrNull<Sprite2D>("GohanPoseCrossfade")?.QueueFree();
        var overlay = new Sprite2D { Name = "GohanPoseCrossfade", Texture = old, FlipH = Model.FlipH };
        Model.AddChild(overlay);
        Model.Texture = next;
        var t = overlay.CreateTween();
        t.TweenProperty(overlay, "modulate:a", 0f, seconds);
        t.TweenCallback(Callable.From(overlay.QueueFree));
    }

    public void PlaySfx(string path, float volumeDb)
    {
        if (!ResourceLoader.Exists(path))
        {
            return;
        }

        var player = new AudioStreamPlayer2D
        {
            Stream = ResourceLoader.Load<AudioStream>(path),
            VolumeDb = volumeDb,
            PitchScale = (float)GD.RandRange(0.97, 1.03),
        };
        AddChild(player);
        player.Finished += player.QueueFree;
        player.Play();
    }
}
