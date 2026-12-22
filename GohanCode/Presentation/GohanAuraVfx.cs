using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;

namespace GohanMod.GohanCode.Presentation;

// 纯表现节点：不返回 Task，也不进入任何战斗结算链。
internal sealed partial class GohanAuraVfx : Node2D
{
    private Sprite2D _staticModel;
    private Node2D _frontRoot;
    private Creature _creature;
    private ShaderMaterial _backMaterial;
    private ShaderMaterial _frontMaterial;
    private LightningBolt[] _lightningBolts = [];

    private GohanAuraPalette _fromPalette;
    private GohanAuraPalette _targetPalette;
    private GohanAuraForm _targetForm;
    private float _elapsed;
    private float _duration;
    private float _colorElapsed;
    private float _lightningElapsed;
    private float _lightningNextFlashDelay;
    private float _lightningFlashDuration;
    private float _currentIntensity;
    private float _visualActivity;
    private float _burstStartIntensity;
    private float _retireStartIntensity;
    private float _retireElapsed;
    private int _lightningStep;
    private int _activeLightningBoltCount;
    private bool _formRefreshPending;
    private bool _burstActive;
    private bool _retiring;

    internal static void TryPlay(Sprite2D staticModel, Creature creature, GohanAuraPlayback playback, GohanAuraForm target)
    {
        try
        {
            if (!IsUsable(staticModel, creature) || staticModel.GetParent() is not Node2D parent)
            {
                return;
            }

            var aura = parent.GetNodeOrNull<GohanAuraVfx>(GohanAuraConfig.NodeName);
            if (aura == null)
            {
                aura = new GohanAuraVfx { Name = GohanAuraConfig.NodeName };
                parent.AddChild(aura);
                if (!aura.Initialize(staticModel, creature))
                {
                    aura.FreeLayers();
                    return;
                }
            }

            aura.Restart(playback, target, false);
        }
        catch (Exception ex)
        {
            GD.PrintErr($"[Gohan][Vfx] GohanAuraVfx.TryPlay failed: {ex.Message}");
        }
    }

    internal static void NotifyFormChangedDeferred(Sprite2D staticModel, Creature creature)
    {
        try
        {
            if (!IsUsable(staticModel, creature) || staticModel.GetParent() is not Node parent)
            {
                return;
            }

            var form = GohanFormVisuals.ResolveCurrentAura(creature);
            var aura = parent.GetNodeOrNull<GohanAuraVfx>(GohanAuraConfig.NodeName);
            if (aura == null && GohanAuraConfig.IsPersistent(form))
            {
                aura = new GohanAuraVfx { Name = GohanAuraConfig.NodeName };
                parent.AddChild(aura);
                if (!aura.Initialize(staticModel, creature))
                {
                    aura.FreeLayers();
                    return;
                }

                aura.StartPersistent(form);
            }

            if (aura != null)
            {
                // 下一帧再读取 Power，保持通知完全脱离结算调用栈。
                aura._formRefreshPending = true;
            }
        }
        catch (Exception ex)
        {
            GD.PrintErr($"[Gohan][Vfx] GohanAuraVfx.NotifyFormChangedDeferred failed: {ex.Message}");
        }
    }

    internal static void Stop(Sprite2D staticModel)
    {
        try
        {
            if (staticModel == null || !GodotObject.IsInstanceValid(staticModel) ||
                staticModel.GetParent() is not Node parent)
            {
                return;
            }

            parent.GetNodeOrNull<GohanAuraVfx>(GohanAuraConfig.NodeName)?.FreeLayers();
        }
        catch (Exception ex)
        {
            GD.PrintErr($"[Gohan][Vfx] GohanAuraVfx.Stop failed: {ex.Message}");
        }
    }

    public override void _Process(double delta)
    {
        if (!IsUsable(_staticModel, _creature))
        {
            FreeLayers();
            return;
        }

        if (_formRefreshPending)
        {
            _formRefreshPending = false;
            HandleFormRefresh(GohanFormVisuals.ResolveCurrentAura(_creature));
        }

        float dt = (float)Math.Max(delta, 0.0);
        _elapsed += dt;
        _colorElapsed += dt;
        _lightningElapsed += dt;
        if (_retiring)
        {
            _retireElapsed += dt;
        }

        if (_burstActive && _elapsed >= _duration)
        {
            CompleteBurst();
            if (IsQueuedForDeletion())
            {
                return;
            }
        }

        if (_retiring && _retireElapsed >= GohanAuraConfig.FadeOutDuration)
        {
            FreeLayers();
            return;
        }

        SyncToModel();
        UpdatePalette();
        UpdateVisibility();
        UpdateLightning();
    }

    private bool Initialize(Sprite2D staticModel, Creature creature)
    {
        if (!ResourceLoader.Exists(GohanAuraConfig.ShaderPath) ||
            !ResourceLoader.Exists(GohanAuraConfig.TexturePath))
        {
            return false;
        }

        var shader = ResourceLoader.Load<Shader>(GohanAuraConfig.ShaderPath);
        var texture = ResourceLoader.Load<Texture2D>(GohanAuraConfig.TexturePath);
        if (shader == null || texture == null)
        {
            return false;
        }

        _staticModel = staticModel;
        _creature = creature;
        _backMaterial = CreateMaterial(
            shader,
            false,
            GohanAuraConfig.BackOpacity,
            0f,
            GohanAuraConfig.BackFlowSpeed);
        _frontMaterial = CreateMaterial(
            shader,
            true,
            GohanAuraConfig.FrontOpacity,
            GohanAuraConfig.FrontPhaseOffset,
            GohanAuraConfig.FrontFlowSpeed);

        AddChild(CreateAuraLayer("BackAura", texture, _backMaterial));
        _frontRoot = new Node2D { Name = GohanAuraConfig.FrontNodeName };
        _frontRoot.AddChild(CreateAuraLayer("FrontAura", texture, _frontMaterial));
        CreateLightningArcs();

        // 前后层靠树顺序夹住人物，不抬 ZIndex，否则会盖住选牌等弹层。
        if (GetParent() is Node parent)
        {
            parent.MoveChild(this, staticModel.GetIndex());
            parent.AddChild(_frontRoot);
            parent.MoveChild(_frontRoot, staticModel.GetIndex() + 1);
        }

        SyncToModel();

        SetProcess(true);
        return true;
    }

    private void Restart(GohanAuraPlayback playback, GohanAuraForm target, bool waitForSuccessfulForm)
    {
        _burstStartIntensity = _currentIntensity;
        _burstActive = true;
        _retiring = false;
        _retireElapsed = 0f;
        _elapsed = 0f;
        _duration = waitForSuccessfulForm
            ? GohanAuraConfig.SuccessfulFormWaitDuration
            : playback == GohanAuraPlayback.Transform
                ? GohanAuraConfig.TransformDuration
                : GohanAuraConfig.ChargeDuration;
        _colorElapsed = GohanAuraConfig.ColorTransitionDuration;
        _lightningElapsed = GohanAuraConfig.PersistentLightningMaxInterval;
        _lightningNextFlashDelay = 0f;
        _formRefreshPending = false;

        var currentForm = GohanFormVisuals.ResolveCurrentAura(_creature);
        _fromPalette = GohanAuraConfig.GetPalette(currentForm);
        _targetPalette = _fromPalette;
        _targetForm = currentForm;

        if (!waitForSuccessfulForm && target != currentForm)
        {
            BeginPaletteTransition(target);
        }

        SetLayersVisible(true);
        UpdatePalette();
        UpdateVisibility();
    }

    private void StartPersistent(GohanAuraForm form)
    {
        _fromPalette = GohanAuraConfig.GetPalette(form);
        _targetPalette = _fromPalette;
        _targetForm = form;
        _colorElapsed = GohanAuraConfig.ColorTransitionDuration;
        _lightningElapsed = GohanAuraConfig.PersistentLightningMaxInterval;
        _lightningNextFlashDelay = 0f;
        _burstActive = false;
        _retiring = false;
        _currentIntensity = GohanAuraConfig.PersistentIntensity;
        SetLayersVisible(true);
        UpdatePalette();
        UpdateVisibility();
    }

    private void HandleFormRefresh(GohanAuraForm form)
    {
        BeginPaletteTransition(form);
        if (_burstActive)
        {
            return;
        }

        if (GohanAuraConfig.IsPersistent(form))
        {
            _retiring = false;
            _retireElapsed = 0f;
            return;
        }

        BeginRetire();
    }

    private void CompleteBurst()
    {
        _burstActive = false;
        _elapsed = 0f;

        var currentForm = GohanFormVisuals.ResolveCurrentAura(_creature);
        BeginPaletteTransition(currentForm);
        if (GohanAuraConfig.IsPersistent(currentForm))
        {
            _retiring = false;
            _retireElapsed = 0f;
            _currentIntensity = GohanAuraConfig.PersistentIntensity;
            return;
        }

        FreeLayers();
    }

    private void BeginRetire()
    {
        if (_retiring)
        {
            return;
        }

        _retiring = true;
        _retireElapsed = 0f;
        _retireStartIntensity = _currentIntensity;
    }

    private void BeginPaletteTransition(GohanAuraForm form)
    {
        if (form == _targetForm)
        {
            return;
        }

        _fromPalette = InterpolatePalette();
        _targetPalette = GohanAuraConfig.GetPalette(form);
        _targetForm = form;
        _colorElapsed = 0f;
        if (_targetPalette.HasLightning)
        {
            _lightningElapsed = GohanAuraConfig.PersistentLightningMaxInterval;
            _lightningNextFlashDelay = 0f;
        }
    }

    private void SyncToModel()
    {
        float scaleRatio = Math.Abs(_staticModel.Scale.X) / GohanAuraConfig.ReferenceModelScale;
        if (!float.IsFinite(scaleRatio) || scaleRatio <= 0.01f)
        {
            scaleRatio = 1f;
        }

        Position = _staticModel.Position + GohanAuraConfig.Offset * scaleRatio;
        Scale = Vector2.One * scaleRatio;
        Rotation = _staticModel.Rotation;
        ZIndex = _staticModel.ZIndex;
        SetLayersVisible(_staticModel.Visible && !_creature.IsDead);

        _frontRoot.Position = Position;
        _frontRoot.Scale = Scale;
        _frontRoot.Rotation = Rotation;
        _frontRoot.ZIndex = ZIndex;
    }

    private void SetLayersVisible(bool visible)
    {
        Visible = visible;
        _frontRoot.Visible = visible;
    }

    private void FreeLayers()
    {
        if (_frontRoot != null && GodotObject.IsInstanceValid(_frontRoot))
        {
            _frontRoot.QueueFree();
        }

        // 同帧再 TryPlay 会按名字找到这个待删节点，先改名
        Name = Name + "_Done";
        QueueFree();
    }

    private void UpdatePalette()
    {
        var palette = InterpolatePalette();
        SetPalette(_backMaterial, palette);
        SetPalette(_frontMaterial, palette);
    }

    private void UpdateVisibility()
    {
        float intensity;
        float activity;
        if (_burstActive)
        {
            float fadeIn = SmoothStep(Math.Clamp(
                _elapsed / GohanAuraConfig.FadeInDuration,
                0f,
                1f));
            float remaining = _duration - _elapsed;
            float fadeOut = SmoothStep(Math.Clamp(
                remaining / GohanAuraConfig.FadeOutDuration,
                0f,
                1f));
            activity = Math.Min(fadeIn, fadeOut);

            float endIntensity = GohanAuraConfig.IsPersistent(
                GohanFormVisuals.ResolveCurrentAura(_creature))
                ? GohanAuraConfig.PersistentIntensity
                : 0f;
            intensity = _elapsed < GohanAuraConfig.FadeInDuration
                ? Mathf.Lerp(_burstStartIntensity, 1f, fadeIn)
                : remaining < GohanAuraConfig.FadeOutDuration
                    ? Mathf.Lerp(endIntensity, 1f, fadeOut)
                    : 1f;
        }
        else if (_retiring)
        {
            float retireProgress = SmoothStep(Math.Clamp(
                _retireElapsed / GohanAuraConfig.FadeOutDuration,
                0f,
                1f));
            intensity = Mathf.Lerp(_retireStartIntensity, 0f, retireProgress);
            activity = 0f;
        }
        else
        {
            intensity = GohanAuraConfig.PersistentIntensity;
            activity = 0f;
        }

        _currentIntensity = intensity;
        _visualActivity = activity;

        _backMaterial.SetShaderParameter("intensity", intensity);
        _frontMaterial.SetShaderParameter("intensity", intensity);
        float flowScale = Mathf.Lerp(
            GohanAuraConfig.PersistentFlowSpeedScale,
            1f,
            activity);
        _backMaterial.SetShaderParameter("flow_speed", GohanAuraConfig.BackFlowSpeed * flowScale);
        _frontMaterial.SetShaderParameter("flow_speed", GohanAuraConfig.FrontFlowSpeed * flowScale);
    }

    private GohanAuraPalette InterpolatePalette()
    {
        float progress = GetColorProgress();
        return new GohanAuraPalette(
            _fromPalette.Primary.Lerp(_targetPalette.Primary, progress),
            _fromPalette.Secondary.Lerp(_targetPalette.Secondary, progress),
            _fromPalette.Lightning.Lerp(_targetPalette.Lightning, progress),
            _targetPalette.HasLightning);
    }

    private float GetColorProgress() => SmoothStep(Math.Clamp(
        _colorElapsed / GohanAuraConfig.ColorTransitionDuration,
        0f,
        1f));

    private static Sprite2D CreateAuraLayer(
        string name,
        Texture2D texture,
        ShaderMaterial material) =>
        new()
        {
            Name = name,
            Texture = texture,
            Scale = GohanAuraConfig.SpriteScale,
            Material = material,
        };

    private static ShaderMaterial CreateMaterial(
        Shader shader,
        bool frontLayer,
        float opacity,
        float phaseOffset,
        float flowSpeed)
    {
        var material = new ShaderMaterial { Shader = shader };
        material.SetShaderParameter("opacity", opacity);
        material.SetShaderParameter("flow_speed", flowSpeed);
        material.SetShaderParameter("front_layer", frontLayer ? 1f : 0f);
        material.SetShaderParameter("phase_offset", phaseOffset);
        material.SetShaderParameter("intensity", 0f);
        return material;
    }

    private static void SetPalette(ShaderMaterial material, GohanAuraPalette palette)
    {
        material.SetShaderParameter("primary_color", palette.Primary);
        material.SetShaderParameter("secondary_color", palette.Secondary);
    }

    private static bool IsUsable(Sprite2D staticModel, Creature creature) =>
        staticModel != null &&
        GodotObject.IsInstanceValid(staticModel) &&
        creature != null &&
        !creature.IsDead;

    private static float SmoothStep(float value) => value * value * (3f - 2f * value);
}
