using Godot;
using GohanMod.GohanCode.Fx;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;

namespace GohanMod.GohanCode.Presentation;

public static partial class GohanCombatPresentation
{
    private static readonly Color GoldBeam = new(1f, 0.58f, 0.06f);
    private static readonly Color GoldCore = new(1f, 0.92f, 0.54f);
    private const float BeamScreenExit = 160f;

    private static readonly GohanBeamFx.Style KamehamehaBeam = new(
        new Color(0.25f, 0.62f, 1f), new Color(0.88f, 0.97f, 1f), 900f, 0.26f, 0.34f, 0.30f, 2.6f);
    private static readonly GohanBeamFx.Style MasenkoBeam = new(
        GoldBeam, GoldCore, 680f, 0.18f, 0.24f, 0.26f, 2.2f);
    private static readonly GohanBeamFx.Style SpecialBeamCannon = new(
        new Color(1f, 0.8f, 0.12f), new Color(1f, 0.97f, 0.7f), 245f,
        0.15f, 0.27f, 0.24f, 1.6f, Coil: true);

    // 野兽饭的魔贯光杀炮：更粗，紫色主光束 + 淡紫螺旋描深紫边。
    private static readonly GohanBeamFx.Style BeastBeamCannon = new(
        new Color(0.62f, 0.3f, 1f), new Color(0.96f, 0.9f, 1f), 400f,
        0.17f, 0.36f, 0.3f, 2.1f, Coil: true, CoilColor: new Color(0.88f, 0.74f, 1f), CoilEdge: new Color(0.5f, 0.08f, 0.95f));

    // 终极魔贯光杀炮：野兽饭那发再粗一圈、持续更久。
    private static readonly GohanBeamFx.Style UltimateBeastCannon = BeastBeamCannon with { CanvasHeight = 520f, Hold = 0.6f, OrbScale = 2.5f };

    // 627 立绘坐标，以画布中心为原点。ToGlobal 把 0.44 缩放和 AlivePosition 一起带入。
    private static readonly Vector2 PalmOffset = new(152f, -77f);
    private static readonly Vector2 NamekPalmOffset = new(162f, 52f);
    private static readonly Vector2 FuturePalmOffset = new(185f, -165f);

    // 魔贯光杀炮发射时伸直的两指指尖，按每个形态的 beam_fire 立绘量出来的。
    private static Vector2 CannonFingertipOffset(string formKey) => formKey switch
    {
        "01_namek" => new Vector2(228f, 38f),
        "02_cell_base" or "03_cell_ss1" or "04_cell_ss2" => new Vector2(246f, -96f),
        "05_highschool" or "06_highschool_ss1" => new Vector2(275f, -105f),
        "07_saiyaman" => new Vector2(292f, -118f),
        "08_super_train" or "09_super_train_ss1" => new Vector2(267f, -120f),
        "10_scholar" => new Vector2(253f, -120f),
        "11_scholar_ss1" => new Vector2(254f, -126f),
        "12_ultimate_orange" or "12_ultimate_purple" => new Vector2(274f, -130f),
        "13_beast" => new Vector2(242f, -98f),
        _ => new Vector2(284f, -156f),
    };
    private const float FullReleaseRadius = 340f;
    private const float FullReleaseDuration = 0.42f;

    internal static void OnUntargetedMasenkoResolved(Creature caster, Creature target)
    {
        try
        {
            if (FindPresenter(caster) is { } presenter)
            {
                PlayBeam(presenter, MasenkoBeam, target);
            }
        }
        catch (Exception ex)
        {
            GD.PrintErr($"[Gohan][Vfx] OnUntargetedMasenkoResolved failed: {ex}");
        }
    }

    private static void PlayBeam(GohanPresenter presenter, GohanBeamFx.Style beam, Creature target)
    {
        var room = NCombatRoom.Instance;
        if (room == null || !GodotObject.IsInstanceValid(presenter.Model) || (target != null && !target.IsAlive))
        {
            return;
        }

        var caster = presenter.Creature;
        var model = presenter.Model;
        var facing = Facing(model);
        IEnumerable<Creature> targets = target != null
            ? [target]
            : caster.CombatState?.HittableEnemies.Where(static enemy => enemy.IsAlive) ?? [];
        float? farthest = null;
        foreach (var enemy in targets)
        {
            if (room.GetCreatureNode(enemy)?.Visuals is { } visuals
                && (farthest == null || visuals.GlobalPosition.X * facing > farthest.Value * facing))
            {
                farthest = visuals.GlobalPosition.X;
            }
        }

        if (farthest == null)
        {
            return;
        }

        var formKey = GohanFormVisuals.ResolveFormKey(caster);
        var hand = beam.Coil ? CannonFingertipOffset(formKey)
            : formKey == "01_namek" ? NamekPalmOffset
            : GohanFormVisuals.IsFuture(formKey) ? FuturePalmOffset
            : PalmOffset;
        if (model.FlipH)
        {
            hand.X = -hand.X;
        }

        var muzzle = model.ToGlobal(model.GetRect().GetCenter() + hand);

        // 光束一律水平笔直朝面向打出去，不斜着瞄敌人。光杀炮贯穿、龟派气功冲出屏幕；其余打到最远那只身后一点。
        var screen = model.GetCanvasTransform().AffineInverse() * model.GetViewportRect();
        var exitX = facing < 0f ? screen.Position.X - BeamScreenExit : screen.End.X + BeamScreenExit;
        var reachX = farthest.Value * facing > muzzle.X * facing ? farthest.Value + facing * 140f : exitX;
        var end = new Vector2(beam.Coil || beam == KamehamehaBeam ? exitX : reachX, muzzle.Y);
        if (beam == SpecialBeamCannon && formKey == "13_beast")
        {
            beam = BeastBeamCannon;
        }

        // 大招（光杀炮、终极魔贯光杀炮）比龟派气功再重一档：出手中震，收尾强震带顿帧。
        var ultimate = beam.Coil;
        GohanBeamFx.Play(presenter, muzzle, end, beam, ultimate ? PlayUltimateBeamFeedback : PlayBeamFeedback);
    }

    private static void PlayUltimateBeamFeedback(bool endBurst)
    {
        try
        {
            PlayImpactFeedback(endBurst ? ShakeStrength.Strong : ShakeStrength.Medium,
                endBurst ? ShakeDuration.Short : ShakeDuration.Long, hitStop: endBurst);
        }
        catch (Exception ex)
        {
            GD.PrintErr($"[Gohan][Vfx] Beam shake failed: {ex}");
        }
    }

    private static void PlayBeamFeedback(bool endBurst)
    {
        try
        {
            PlayImpactFeedback(endBurst ? ShakeStrength.Medium : ShakeStrength.Weak,
                endBurst ? ShakeDuration.Short : ShakeDuration.Normal, hitStop: false);
        }
        catch (Exception ex)
        {
            GD.PrintErr($"[Gohan][Vfx] Beam shake failed: {ex}");
        }
    }

    private static void PlayFullRelease(GohanPresenter presenter)
    {
        if (!GodotObject.IsInstanceValid(presenter.Model))
        {
            return;
        }

        var holder = new Node2D { Name = "GohanFullReleaseFx", ZIndex = 26 };
        presenter.AddChild(holder);
        holder.GlobalPosition = presenter.Model.GlobalPosition;
        holder.GlobalScale = Vector2.One;
        GohanFxKit.FreeLater(holder, FullReleaseDuration + 0.1f);

        GohanBeamFx.SpawnRing(holder, Colors.White, 58f, FullReleaseRadius, FullReleaseDuration);
        GohanBeamFx.SpawnRing(holder, new Color(1f, 1f, 1f, 0.64f), 36f, FullReleaseRadius * 0.78f, 0.33f, 0.07f);
        var flash = new Sprite2D
        {
            Texture = GohanFxKit.SoftDot,
            Material = GohanFxKit.Additive(),
            Scale = Vector2.One * 1.25f,
        };
        holder.AddChild(flash);
        var tween = holder.CreateTween().SetParallel();
        tween.TweenProperty(flash, "scale", Vector2.One * 3f, 0.23f)
            .SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
        tween.TweenProperty(flash, "modulate:a", 0f, 0.23f);
        PlayBeamFeedback(endBurst: true);
    }
}
