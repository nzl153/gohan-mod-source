using Godot;
using GohanMod.GohanCode.Cards.Common;
using GohanMod.GohanCode.Cards.Rare;
using GohanMod.GohanCode.Cards.Token;
using GohanMod.GohanCode.Cards.Uncommon;
using GohanMod.GohanCode.Fx;
using GohanMod.GohanCode.Growth;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;

namespace GohanMod.GohanCode.Presentation;

// 普通近战三档打击感，以及减益、害怕、能力牌的统一反馈。画面在 Fx/GohanStrikeFx。
public static partial class GohanCombatPresentation
{
    private static readonly Dictionary<Type, GohanStrikeTier> StrikeTiers = new()
    {
        [typeof(GohanSmallCharge)] = GohanStrikeTier.Heavy,
        [typeof(GohanCornered)] = GohanStrikeTier.Heavy,
        [typeof(GohanEndOfFear)] = GohanStrikeTier.Heavy,
        [typeof(GohanIsThatAll)] = GohanStrikeTier.Heavy,
        [typeof(GohanMakeYouSuffer)] = GohanStrikeTier.Heavy,
        [typeof(GohanHiddenPower)] = GohanStrikeTier.Ki,
        [typeof(GohanBattleInstinct)] = GohanStrikeTier.Ki,
        [typeof(GohanAcademicProof)] = GohanStrikeTier.Ki,
        [typeof(GohanKiBarrage)] = GohanStrikeTier.Ki,
    };

    private const string MarkMetaKey = "gohan_mark_ms";
    private static ulong _lastFearMs;

    private static GohanStrikeTier StrikeTierOf(CardModel card) =>
        StrikeTiers.GetValueOrDefault(card.GetType(), GohanStrikeTier.Light);

    private static void PlayStrikeHit(Node2D anchor, GohanPresenter presenter, List<Creature> targets, GohanStrikeTier tier)
    {
        GohanSfx.Play(presenter, tier switch
        {
            GohanStrikeTier.Heavy => "hit_heavy",
            GohanStrikeTier.Ki => "hit_ki",
            _ => "hit_light",
        }, tier == GohanStrikeTier.Light ? -8f : -6f);
        if (tier == GohanStrikeTier.Heavy)
        {
            PlayImpactFeedback(ShakeStrength.Medium, ShakeDuration.Short, hitStop: true);
        }
        else
        {
            PlayImpactFeedback(tier == GohanStrikeTier.Ki ? ShakeStrength.Weak : ShakeStrength.VeryWeak, ShakeDuration.Short, hitStop: false);
        }

        foreach (var enemy in targets)
        {
            if (tier == GohanStrikeTier.Light || !GodotObject.IsInstanceValid(anchor) || !GodotObject.IsInstanceValid(presenter.Model))
            {
                SpawnMeleeImpactFx(enemy);
                continue;
            }

            if (enemy.CurrentHp > 0 && EnemyCenter(enemy) is { } center)
            {
                GohanStrikeFx.Impact(anchor, center, EnemyFoot(enemy) ?? center + new Vector2(0f, 120f), Facing(presenter.Model), tier);
            }
        }
    }

    private static void PlayPowerRing(GohanPresenter presenter, Player player)
    {
        if (presenter.GetParent() is not Node2D layer)
        {
            return;
        }

        var tint = GohanGrowth.GetRoute(player) switch
        {
            GohanRoute.Scholar => new Color(0.4f, 0.8f, 1f),
            GohanRoute.Fighter => new Color(1f, 0.35f, 0.25f),
            _ => GohanStrikeFx.KiGold,
        };
        var size = BodySize(presenter.Model);
        GohanStrikeFx.PowerRing(layer, BodyCenter(presenter.Model) + new Vector2(0f, size.Y * 0.47f), size.Y, tint);
    }

    // 悟饭给敌人上减益：紫色下压箭头。同一个敌人同一瞬间叠几层只播一次。
    public static void OnDebuffApplied(Creature applier, Creature enemy)
    {
        try
        {
            var presenter = FindPresenter(applier);
            var now = Time.GetTicksMsec();
            // 去重时间记在敌人节点上，敌人没了就跟着没了。
            var node = NCombatRoom.Instance?.GetCreatureNode(enemy);
            if (presenter?.GetParent() is not Node2D layer || node == null || EnemyCenter(enemy) is not { } center
                || now - (ulong)node.GetMeta(MarkMetaKey, 0UL) < 250)
            {
                return;
            }

            node.SetMeta(MarkMetaKey, now);
            GohanSfx.Play(presenter, "debuff", -9f);
            GohanStrikeFx.DebuffMark(layer, center, 260f);
        }
        catch (Exception ex)
        {
            GD.PrintErr($"[Gohan][Vfx] OnDebuffApplied failed: {ex.Message}");
        }
    }

    public static void OnFearGained(Creature creature)
    {
        try
        {
            var presenter = FindPresenter(creature);
            var now = Time.GetTicksMsec();
            if (presenter?.GetParent() is not Node2D layer || now - _lastFearMs < 250)
            {
                return;
            }

            _lastFearMs = now;
            GohanSfx.Play(presenter, "fear_shiver", -8f);
            var model = presenter.Model;
            GohanStrikeFx.FearShiver(layer, model, BodyCenter(model) + new Vector2(0f, -BodySize(model).Y * 0.3f));
        }
        catch (Exception ex)
        {
            GD.PrintErr($"[Gohan][Vfx] OnFearGained failed: {ex.Message}");
        }
    }

    public static void OnFearExhausted(Creature creature)
    {
        try
        {
            var presenter = FindPresenter(creature);
            var now = Time.GetTicksMsec();
            if (presenter?.GetParent() is not Node2D layer || now - _lastFearMs < 150)
            {
                return;
            }

            _lastFearMs = now;
            GohanSfx.Play(presenter, "fear_break", -7f);
            GohanStrikeFx.FearShatter(layer, BodyCenter(presenter.Model) + new Vector2(0f, -BodySize(presenter.Model).Y * 0.08f));
        }
        catch (Exception ex)
        {
            GD.PrintErr($"[Gohan][Vfx] OnFearExhausted failed: {ex.Message}");
        }
    }
}
