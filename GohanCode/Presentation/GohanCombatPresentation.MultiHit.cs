using Godot;
using GohanMod.GohanCode.Cards.Common;
using GohanMod.GohanCode.Cards.Rare;
using GohanMod.GohanCode.Cards.Uncommon;
using GohanMod.GohanCode.Fx;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;

namespace GohanMod.GohanCode.Presentation;

// 多段攻击逐段特效，都挂在卡的 WithHitVfxNode 上（段数由害怕数、潜力算出来，只有逐段回调才对得上）。
// 拳脚连打：本体原地留残影变淡，敌人身边闪出出拳残像。气弹连射：站定推掌，每段飞一颗气弹。
public static partial class GohanCombatPresentation
{
    private static readonly HashSet<Type> AfterimageCards =
    [
        typeof(GohanRapidKicks),
        typeof(GohanHiddenPower),
        typeof(GohanEndOfFear),
    ];

    private const float AfterimageReappearDelay = 0.35f;

    private static GohanPresenter _afterimagePresenter;
    private static GohanPresenter _volleyPresenter;
    private static int _afterimageHitIndex;
    private static int _afterimageSerial;

    private static Color? AfterimageTint(GohanPresenter presenter)
    {
        var form = GohanFormVisuals.ResolveAuraForm(presenter.ShownKey);
        return form == GohanAuraForm.Base ? null : GohanAuraConfig.GetPalette(form).Primary;
    }

    private static bool TryBeginAfterimage(GohanPresenter presenter, CardModel card)
    {
        if (card is GohanKiBarrage)
        {
            _volleyPresenter = presenter;
            presenter.HoldPose("kamehameha", 0.5f);
            return true;
        }

        if (!AfterimageCards.Contains(card.GetType()) || presenter.Model.GetParent() is not Node2D layer)
        {
            return false;
        }

        _afterimagePresenter = presenter;
        _afterimageHitIndex = 0;
        GohanAfterimageFx.LeaveGhost(layer, presenter.Model, AfterimageTint(presenter));
        presenter.Model.CreateTween().TweenProperty(presenter.Model, "modulate:a", 0.28f, 0.06f);
        GohanSfx.Play(presenter, "phantom", -8f);
        ScheduleAfterimageReappear(presenter.Model, AfterimageReappearDelay + 0.4f);
        return true;
    }

    // 每段命中顺延，最后一段打完一会儿本体再显形。
    private static void ScheduleAfterimageReappear(Sprite2D model, float delay)
    {
        var serial = ++_afterimageSerial;
        model.GetTree().CreateTimer(delay).Timeout += () =>
        {
            if (serial == _afterimageSerial && GodotObject.IsInstanceValid(model))
            {
                GohanAfterimageFx.Reappear(model, 0.1f);
            }
        };
    }

    public static Node2D CreateAfterimageHitVfx(Creature enemy)
    {
        try
        {
            var presenter = _afterimagePresenter;
            if (!GodotObject.IsInstanceValid(presenter) || presenter.Model.GetParent() is not Node2D layer
                || EnemyCenter(enemy) is not { } chest)
            {
                return null;
            }

            var model = presenter.Model;
            var pose = GohanFormVisuals.Load(presenter.ShownKey, "attack") ?? model.Texture;
            var height = model.Texture.GetHeight() * model.GlobalScale.Y;
            var restY = layer.ToGlobal(GohanFormVisuals.AlivePositionFor(presenter.ShownKey)).Y;
            GohanAfterimageFx.Strike(layer, pose, model.GlobalScale, height, chest, EnemyHalfWidth(enemy), _afterimageHitIndex++, restY, AfterimageTint(presenter));
            GohanSfx.Play(presenter, "hit_light", -10f);
            PlayImpactFeedback(ShakeStrength.VeryWeak, ShakeDuration.Short, hitStop: false);
            ScheduleAfterimageReappear(model, AfterimageReappearDelay);
        }
        catch (Exception ex)
        {
            GD.PrintErr($"[Gohan][Vfx] Afterimage hit failed: {ex.Message}");
        }

        return null;
    }

    // 气弹连射每段：推掌姿势续上，掌心飞出一颗气弹打向这一段的目标（随机目标逐段不同）。
    public static Node2D CreateKiVolleyHitVfx(Creature enemy)
    {
        try
        {
            var presenter = _volleyPresenter;
            if (!GodotObject.IsInstanceValid(presenter) || presenter.GetParent() is not Node2D layer
                || EnemyCenter(enemy) is not { } target)
            {
                return null;
            }

            var model = presenter.Model;
            presenter.HoldPose("kamehameha", 0.4f);
            var palm = BodyCenter(model) + new Vector2(Facing(model) * BodySize(model).X * 0.3f, -BodySize(model).Y * 0.08f);
            var spread = new Vector2(0f, (float)GD.RandRange(-28.0, 28.0));
            GohanSfx.Play(presenter, "ki_blast", -9f);
            GohanMoveFx.KiBlast(layer, palm, target + spread, false,
                () => PlayImpactFeedback(ShakeStrength.VeryWeak, ShakeDuration.Short, hitStop: false));
        }
        catch (Exception ex)
        {
            GD.PrintErr($"[Gohan][Vfx] Ki volley hit failed: {ex.Message}");
        }

        return null;
    }

    private static float EnemyHalfWidth(Creature enemy)
    {
        var sprite = NCombatRoom.Instance?.GetCreatureNode(enemy)?.Visuals?.GetNodeOrNull<Sprite2D>("StaticModel");
        return sprite?.Texture == null ? 90f : sprite.GetRect().Size.X * Mathf.Abs(sprite.GlobalScale.X) * 0.5f;
    }
}
