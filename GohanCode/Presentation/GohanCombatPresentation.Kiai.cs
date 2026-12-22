using Godot;
using GohanMod.GohanCode.Cards;
using GohanMod.GohanCode.Cards.Common;
using GohanMod.GohanCode.Cards.Rare;
using GohanMod.GohanCode.Cards.Token;
using GohanMod.GohanCode.Cards.Uncommon;
using GohanMod.GohanCode.Future;
using GohanMod.GohanCode.Fx;
using GohanMod.GohanCode.Potential;
using GohanMod.GohanCode.Powers;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;

namespace GohanMod.GohanCode.Presentation;

// 招式特效接线：气弹、扫腿、气浪、冲撞、护盾。画面本身在 Fx/GohanMoveFx（离线预览同一份）。
public static partial class GohanCombatPresentation
{
    private const float KiaiHitSeconds = 0.22f;
    private static ulong _lastShieldMs;

    private static Vector2 BodyCenter(Sprite2D model) => model.ToGlobal(model.GetRect().GetCenter());

    private static Vector2 BodySize(Sprite2D model) => model.GetRect().Size * model.GlobalScale.Abs();

    private static float Facing(Sprite2D model) => GohanFxKit.FacingSign(model);

    private static Vector2? EnemyCenter(Creature enemy)
    {
        if (enemy == null || NCombatRoom.Instance?.GetCreatureNode(enemy)?.Visuals is not Node2D ev)
        {
            return null;
        }

        return ev.GetNodeOrNull<Node2D>("CenterPos")?.GlobalPosition ?? ev.GlobalPosition + new Vector2(0f, -100f);
    }

    private static Vector2? EnemyFoot(Creature enemy) =>
        NCombatRoom.Instance?.GetCreatureNode(enemy)?.Visuals is Node2D ev ? ev.GlobalPosition : null;

    // 返回 true 表示这张牌由这里接管了演出。
    private static bool TryPlayMove(GohanPresenter presenter, CardModel card, CardPlay cardPlay)
    {
        if (presenter.GetParent() is not Node2D layer)
        {
            return false;
        }

        var model = presenter.Model;
        switch (card)
        {
            case GohanKiBlast or GohanCalculateTrajectory
                when (GohanCardRules.ResolveDualStance(presenter.Creature.Player) == GohanStance.Awakened
                    || (!GohanFuture.IsActive(presenter.Creature) && presenter.Creature.HasPower<DoubleLifePower>()))
                && EnemyCenter(cardPlay.Target) is { } target:
            {
                presenter.HoldPose("attack", 0.45f);
                var palm = BodyCenter(model) + new Vector2(Facing(model) * BodySize(model).X * 0.42f, -BodySize(model).Y * 0.14f);
                GohanSfx.Play(presenter, "ki_blast");
                GohanMoveFx.KiBlast(layer, palm, target, card is GohanCalculateTrajectory,
                    () => PlayImpactFeedback(ShakeStrength.Weak, ShakeDuration.Short, hitStop: false));
                return true;
            }

            case GohanSweepingStrike:
            {
                presenter.HoldPose("attack", 0.45f);
                var enemies = presenter.Creature.CombatState?.HittableEnemies.Where(static e => e.IsAlive)
                    .Select(EnemyFoot).Where(static p => p != null).Select(static p => p.Value + new Vector2(0f, -40f)).ToArray() ?? [];
                var foot = BodyCenter(model) + new Vector2(Facing(model) * BodySize(model).X * 0.2f, BodySize(model).Y * 0.42f);
                GohanSfx.Play(presenter, "sweep");
                GohanMoveFx.Sweep(layer, foot, Facing(model), enemies,
                    () => PlayImpactFeedback(ShakeStrength.Weak, ShakeDuration.Short, hitStop: false));
                return true;
            }

            case GohanPowerUp or GohanFuriousRoar:
                presenter.HoldPose("charge", 0.8f);
                presenter.Aura(GohanAuraPlayback.Charge);
                GohanMoveFx.KiaiWave(layer, BodyCenter(model), new Color(1f, 0.96f, 0.8f));
                GohanSfx.Play(presenter, "ki_wave");
                PlayImpactFeedback(ShakeStrength.Weak, ShakeDuration.Short, hitStop: false);
                return true;

            case GohanAngryHeadbutt or GohanLeaveMyDadAlone:
            {
                var target = EnemyCenter(cardPlay.Target);
                var start = model.GlobalPosition;
                var end = target is { } t ? new Vector2(Mathf.Lerp(start.X, t.X, 0.6f), start.Y) : start + new Vector2(Facing(model) * 300f, 0f);
                GohanMoveFx.DashTrail(layer, model, start, end, new Color(1f, 0.9f, 0.55f));
                GohanSfx.Play(presenter, "dash");
                GohanSfx.Play(presenter, "hit_heavy", -6f, MeleeContactSeconds);
                presenter.Lunge(1);
                presenter.HoldPose("attack", 0.3f);
                presenter.GetTree().CreateTimer(MeleeContactSeconds).Timeout += () =>
                {
                    PlayImpactFeedback(ShakeStrength.Medium, ShakeDuration.Short, hitStop: true);
                    if (target is { } at && GodotObject.IsInstanceValid(layer))
                    {
                        GohanMoveFx.Burst(layer, at, new Color(1f, 0.75f, 0.35f), 1.6f);
                    }
                };
                return true;
            }
        }

        return false;
    }

    // 气合：悟空的孩子觉醒面，气浪扫过全体后命中。
    private static void PlayKiaiWave(GohanPresenter presenter)
    {
        if (presenter.GetParent() is not Node2D layer || presenter.Creature?.CombatState is not { } combat)
        {
            return;
        }

        GohanMoveFx.KiaiWave(layer, BodyCenter(presenter.Model), new Color(1f, 0.96f, 0.8f));
        var targets = combat.HittableEnemies.Where(static e => e.IsAlive).ToList();
        GohanSfx.Play(presenter, "hit_heavy", -7f, KiaiHitSeconds);
        presenter.GetTree().CreateTimer(KiaiHitSeconds).Timeout += () =>
        {
            PlayImpactFeedback(ShakeStrength.Medium, ShakeDuration.Short, hitStop: true);
            foreach (var enemy in targets)
            {
                SpawnMeleeImpactFx(enemy);
            }
        };
    }

    // 得格挡时身前亮一道护盾；守护类大牌整个人罩住。同一瞬间连续加格挡只播一次。
    public static void OnBlockGained(Creature creature, CardModel cardSource)
    {
        try
        {
            var presenter = FindPresenter(creature);
            var now = Time.GetTicksMsec();
            if (presenter == null || cardSource == null || now - _lastShieldMs < 300 || presenter.GetParent() is not Node2D layer)
            {
                return;
            }

            _lastShieldMs = now;
            GohanSfx.Play(presenter, "shield", -8f);
            var big = cardSource is GohanProtectEarth or GohanShieldAlly or GohanProtectFamily;
            GohanMoveFx.Shield(layer, BodyCenter(presenter.Model), BodySize(presenter.Model), Facing(presenter.Model), big);
        }
        catch (Exception ex)
        {
            GD.PrintErr($"[Gohan][Vfx] OnBlockGained failed: {ex.Message}");
        }
    }
}
