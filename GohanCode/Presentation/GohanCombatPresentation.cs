using Godot;
using GohanMod.GohanCode.Cards.Basic;
using GohanMod.GohanCode.Cards;
using GohanMod.GohanCode.Cards.Common;
using GohanMod.GohanCode.Cards.Rare;
using GohanMod.GohanCode.Cards.Token;
using GohanMod.GohanCode.Cards.Uncommon;
using GohanMod.GohanCode.Character;
using GohanMod.GohanCode.Forms;
using GohanMod.GohanCode.Future;
using GohanMod.GohanCode.Fx;
using GohanMod.GohanCode.Future.Cards;
using GohanMod.GohanCode.Potential;
using GohanMod.GohanCode.Powers;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;

namespace GohanMod.GohanCode.Presentation;

/// <summary>
/// 悟饭战斗表现入口。纯表现：不返回 Task，不进结算链，读不到节点就什么都不做。
/// 节奏常量照卡卡罗特实机调好的那套（起手 0.06 / 接触 0.115 / 循环 0.21）。
/// </summary>
public static partial class GohanCombatPresentation
{
    private const string Sfx = "res://Gohan/Audio/sfx/";
    private const float MeleeStrikeStartSeconds = 0.06f;
    private const float MeleeContactSeconds = 0.115f;
    private const float MeleeLoopSeconds = 0.21f;

    private static readonly Dictionary<Type, int> AttackRepeats = new()
    {
        [typeof(GohanInOneBreath)] = 2,
    };

    internal static GohanPresenter FindPresenter(Creature creature)
    {
        if (creature?.Player?.Character is not Gohan)
        {
            return null;
        }

        var visuals = NCombatRoom.Instance?.GetCreatureNode(creature)?.Visuals;
        return visuals?.GetNodeOrNull<GohanPresenter>(GohanPresenter.NodeName);
    }

    /// <summary>NCreature 就绪 / 死亡 / 复活时调用：挂上表现节点并按当前状态刷新立绘。</summary>
    public static void Attach(Creature creature)
    {
        try
        {
            if (creature?.Player?.Character is not Gohan)
            {
                return;
            }

            var visuals = NCombatRoom.Instance?.GetCreatureNode(creature)?.Visuals;
            var model = visuals?.GetNodeOrNull<Sprite2D>("StaticModel");
            if (model == null)
            {
                return;
            }

            var presenter = visuals.GetNodeOrNull<GohanPresenter>(GohanPresenter.NodeName);
            if (presenter == null)
            {
                presenter = new GohanPresenter { Name = GohanPresenter.NodeName };
                visuals.AddChild(presenter);
                presenter.Init(creature, model);
            }

            presenter.RefreshNow();
        }
        catch (Exception ex)
        {
            GD.PrintErr($"[Gohan][Vfx] Attach failed: {ex.Message}");
        }
    }

    public static void OnCardPlayed(Player player, CardPlay cardPlay)
    {
        try
        {
            var card = cardPlay?.Card;
            var presenter = FindPresenter(player?.Creature);
            if (card == null || presenter == null || card.Owner != player)
            {
                return;
            }

            if (card is GohanGotenAttack)
            {
                var goten = GohanFormState.GetAliveGoten(player.Creature);
                GotenPresenter.Find(NCombatRoom.Instance?.GetCreatureNode(goten))?.PlayAttack();
                return;
            }

            if (card is GohanBurstMasenko)
            {
                var awakened = GohanCardRules.ResolveDualStance(player) == GohanStance.Awakened;
                if (awakened || cardPlay.Target != null)
                {
                    PlayBurstMasenko(presenter, awakened, awakened ? null : cardPlay.Target);
                }
                return;
            }

            if (card is GohanSpecialBeamCannon)
            {
                GohanBeamChargeHold.Begin(presenter, CreateWhiteGlowTexture(0f));
                GohanSfx.Play(presenter, "beam_charge", -8f);
                return;
            }

            if (card is GohanUltimateMasenko)
            {
                GohanBeamChargeHold.Begin(presenter, CreateWhiteGlowTexture(0f));
                GohanSfx.Play(presenter, "orb_charge");
                return;
            }

            if (card is GohanKamehameha or GohanFatherSonKamehameha or GohanMasenko or GohanFutureOneArmMasenko)
            {
                // 父子龟派气功懦弱面只加潜力，不发射光束。
                var firesFatherSonBeam = card is not GohanFatherSonKamehameha
                    || GohanCardRules.ResolveDualStance(player) == GohanStance.Awakened
                    || (!GohanFuture.IsActive(player.Creature) && player.Creature.HasPower<DoubleLifePower>());
                if (!firesFatherSonBeam)
                {
                    presenter.HoldPose("charge", 1.1f);
                    presenter.Aura(GohanAuraPlayback.Charge);
                    return;
                }

                var isKamehameha = card is GohanKamehameha or GohanFatherSonKamehameha;
                var beam = isKamehameha ? KamehamehaBeam : MasenkoBeam;
                presenter.HoldPose("kamehameha", beam.Duration);
                if (isKamehameha)
                {
                    presenter.PlaySfx(Sfx + "sfx_kamehameha_a.ogg", -3f);
                }
                else
                {
                    GohanSfx.Play(presenter, "burst_masenko", -4f);
                }

                var hitsAll = card.TargetType == TargetType.AllEnemies
                    || card is GohanFatherSonKamehameha
                    || (card is GohanDualCard && GohanCardRules.ResolveDualStance(player) == GohanStance.Awakened);
                if (hitsAll || cardPlay.Target != null)
                {
                    PlayBeam(presenter, beam, hitsAll ? null : cardPlay.Target);
                }
                return;
            }

            if (TryPlayStory(presenter, card) || TryPlayMove(presenter, card, cardPlay))
            {
                return;
            }

            // 攻击牌里不冲上去打人的：懦弱面只抽牌或反击，捡石头和乱发气弹是扔出去的。
            if (AttackCueOf(card, player) is { } attackCue)
            {
                PlaySkillCue(presenter, attackCue);
                return;
            }

            if (card is GohanPickUpRock && EnemyCenter(cardPlay.Target) is { } rockTarget)
            {
                PlayRockThrow(presenter, rockTarget);
                return;
            }

            if (card is GohanPanicBlast)
            {
                PlayPanicBlast(presenter);
                return;
            }

            if (card is GohanSonOfGoku && GohanCardRules.ResolveDualStance(player) == GohanStance.Awakened)
            {
                presenter.HoldPose("charge", 0.7f);
                presenter.Aura(GohanAuraPlayback.Charge);
                PlayKiaiWave(presenter);
                GohanSfx.Play(presenter, "kiai_heavy", -3f);
                return;
            }

            if (card is GohanFullRelease)
            {
                presenter.HoldPose("charge", 0.6f);
                presenter.Aura(GohanAuraPlayback.Charge);
                PlayFullRelease(presenter);
                GohanSfx.Play(presenter, "ki_wave");
                return;
            }

            if (TryBeginAfterimage(presenter, card))
            {
                return;
            }

            if (card.Type == CardType.Attack)
            {
                var repeats = AttackRepeats.GetValueOrDefault(card.GetType(), 1);
                presenter.Lunge(repeats);
                presenter.HoldPose("attack", 0.14f * repeats + 0.12f);
                ScheduleImpacts(presenter, cardPlay, repeats, MeleeContactSeconds, StrikeTierOf(card));
                return;
            }

            if (card.Type == CardType.Power)
            {
                PlayPowerRing(presenter, player);
                GohanSfx.Play(presenter, "power_card", -8f);
            }

            if (card is GohanQiqiMeal)
            {
                GohanMealFx.Play(presenter.Model);
            }

            if (SkillCueOf(card, player) is { } cue)
            {
                PlaySkillCue(presenter, cue);
                return;
            }

            // 技能 / 能力：集气，只换姿势不动身体；气焰爆一下。
            presenter.HoldPose("charge", 1.1f);
            presenter.Aura(GohanAuraPlayback.Charge);
        }
        catch (Exception ex)
        {
            GD.PrintErr($"[Gohan][Vfx] OnCardPlayed failed: {ex.Message}");
        }
    }

    private static bool ShowsAwakenedSkill(Player player) =>
        GohanCardRules.ResolveDualStance(player) == GohanStance.Awakened
        || (!GohanFuture.IsActive(player.Creature) && player.Creature.HasPower<DoubleLifePower>());

    public static void OnHpLost(Creature creature)
    {
        try
        {
            var presenter = FindPresenter(creature);
            if (presenter == null || creature.IsDead)
            {
                return;
            }

            presenter.Recoil();
            presenter.HoldPose("hurt", 0.22f);
        }
        catch (Exception ex)
        {
            GD.PrintErr($"[Gohan][Vfx] OnHpLost failed: {ex.Message}");
        }
    }

    public static void OnBeamCannonFired(Creature creature) =>
        PlayDelayedBeam(creature, SpecialBeamCannon, "beam_fire", "beam_cannon_fire", nameof(OnBeamCannonFired));

    // 终极魔贯光杀炮：野兽饭指尖发射，比普通光杀炮更粗更久。
    public static void OnUltimateMasenkoFired(Creature creature) =>
        PlayDelayedBeam(creature, UltimateBeastCannon, "beam_fire", "beam_cannon_fire", nameof(OnUltimateMasenkoFired));

    private static void PlayDelayedBeam(Creature creature, GohanBeamFx.Style beam, string pose, string sfx, string entry)
    {
        try
        {
            var presenter = FindPresenter(creature);
            if (presenter == null)
            {
                return;
            }

            presenter.ReleaseHeldPose();
            presenter.HoldPose(pose, beam.Duration);
            PlayBeam(presenter, beam, null);
            GohanSfx.Play(presenter, sfx, -4f);
        }
        catch (Exception ex)
        {
            GD.PrintErr($"[Gohan][Vfx] {entry} failed: {ex}");
        }
    }

    private static void ScheduleImpacts(GohanPresenter presenter, CardPlay cardPlay, int repeats, float firstContact, GohanStrikeTier tier)
    {
        var tree = presenter.GetTree();
        var anchor = presenter.GetParent() as Node2D;
        var targets = ResolveTargets(presenter.Creature, cardPlay);
        if (tree == null || anchor == null)
        {
            return;
        }

        for (var i = 0; i < Math.Clamp(repeats, 1, 5); i++)
        {
            var wind = MeleeStrikeStartSeconds + i * MeleeLoopSeconds;
            var hit = firstContact + i * MeleeLoopSeconds;
            if (firstContact == MeleeContactSeconds)
            {
                tree.CreateTimer(wind).Timeout += () =>
                {
                    if (GodotObject.IsInstanceValid(anchor) && GodotObject.IsInstanceValid(presenter.Model))
                    {
                        SpawnPunchWindStreak(anchor, presenter.Model);
                    }
                };
            }

            tree.CreateTimer(hit).Timeout += () => PlayStrikeHit(anchor, presenter, targets, tier);
        }
    }

    private static List<Creature> ResolveTargets(Creature owner, CardPlay cardPlay)
    {
        if (cardPlay.Target != null)
        {
            return [cardPlay.Target];
        }

        return owner?.CombatState?.HittableEnemies.Where(static e => e.IsAlive).ToList() ?? [];
    }

    // 打击反馈走原版 NGame，会读玩家的震屏强度设置。
    internal static void PlayImpactFeedback(ShakeStrength strength, ShakeDuration duration, bool hitStop)
    {
        var game = NGame.Instance;
        if (game == null)
        {
            return;
        }

        game.ScreenShake(strength, duration);
        if (hitStop)
        {
            game.DoHitStop(strength, duration);
        }
    }

    private static void SpawnPunchWindStreak(Node2D anchor, Sprite2D model)
    {
        var holder = new Node2D { Name = "GohanPunchWind", ZIndex = 23 };
        anchor.AddChild(holder);
        var start = model.GlobalPosition + new Vector2(54f, -40f);
        holder.GlobalPosition = start;
        var tex = CreateStreakTexture();
        float[] ys = [-13f, 0f, 13f];
        float[] alphas = [0.45f, 0.9f, 0.45f];
        float[] lens = [0.7f, 1f, 0.7f];
        for (var i = 0; i < ys.Length; i++)
        {
            var streak = new Sprite2D
            {
                Texture = tex,
                Offset = new Vector2(64f, 0f),
                Position = new Vector2(0f, ys[i]),
                Scale = new Vector2(0.1f, 0.3f),
                Modulate = new Color(1f, 1f, 1f, alphas[i]),
                Material = CreateAdditiveMaterial(),
            };
            holder.AddChild(streak);
            var t = streak.CreateTween().SetParallel();
            t.TweenProperty(streak, "scale:x", 1.5f * lens[i], 0.09).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
            t.TweenProperty(streak, "modulate:a", 0f, 0.14).SetDelay(0.05);
        }

        var move = holder.CreateTween();
        move.TweenProperty(holder, "global_position", start + new Vector2(210f, 0f), 0.13).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        GohanFxKit.FreeLater(holder, 0.3f);
    }

    private static void SpawnMeleeImpactFx(Creature enemy)
    {
        if (enemy == null || enemy.CurrentHp <= 0 || NCombatRoom.Instance?.GetCreatureNode(enemy)?.Visuals is not Node2D ev)
        {
            return;
        }

        var holder = new Node2D { Name = "GohanMeleeImpactFx", ZIndex = 33 };
        ev.AddChild(holder);
        holder.GlobalPosition = (ev.GetNodeOrNull<Node2D>("CenterPos")?.GlobalPosition ?? ev.GlobalPosition + new Vector2(0f, -100f));

        var flash = CreateWhiteGlow(0f);
        flash.Scale = new Vector2(0.45f, 0.45f);
        flash.Modulate = new Color(1f, 1f, 1f, 0f);
        holder.AddChild(flash);
        var ft = flash.CreateTween().SetParallel();
        ft.TweenProperty(flash, "scale", new Vector2(1.45f, 1.45f), 0.10).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        ft.TweenProperty(flash, "modulate:a", 1f, 0.04);
        ft.Chain().TweenProperty(flash, "modulate:a", 0f, 0.14);

        var ring = CreateRingSprite(new Color(1f, 0.95f, 0.82f, 0.5f));
        ring.Scale = new Vector2(0.25f, 0.25f);
        holder.AddChild(ring);
        var rt = ring.CreateTween().SetParallel();
        rt.TweenProperty(ring, "scale", new Vector2(2.5f, 2.5f), 0.12).SetTrans(Tween.TransitionType.Expo).SetEase(Tween.EaseType.Out);
        rt.TweenProperty(ring, "modulate:a", 0f, 0.16);

        var tex = CreateStreakTexture();
        foreach (var angle in new[] { -0.4f, 0f, 0.4f })
        {
            var streak = new Sprite2D
            {
                Texture = tex,
                Material = CreateAdditiveMaterial(),
                Rotation = angle,
                Scale = new Vector2(0.2f, 0.18f),
                Modulate = new Color(1f, 1f, 1f, 0.9f),
            };
            holder.AddChild(streak);
            var st = streak.CreateTween().SetParallel();
            st.TweenProperty(streak, "scale:x", 1.0f, 0.14).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
            st.TweenProperty(streak, "modulate:a", 0f, 0.2);
        }

        GohanFxKit.FreeLater(holder, 0.5f);
    }
}
