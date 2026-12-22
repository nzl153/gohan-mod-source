#nullable enable
using Godot;
using GohanMod.GohanCode.Config;
using GohanMod.GohanCode.Fx;
using GohanMod.GohanCode.Monsters.Act4;
using GohanMod.GohanCode.Presentation;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;

namespace GohanMod.GohanCode.Monsters;

/// <summary>四个龙珠敌人的表现：把 GohanEnemyFx 接到战斗里的立绘、目标和手牌上。只读状态，不改游戏逻辑。</summary>
internal static class EnemyPresenter
{
    internal static Sprite2D? Sprite(Creature creature) =>
        NCombatRoom.Instance?.GetCreatureNode(creature)?.Visuals?.GetNodeOrNull<Sprite2D>("Visuals/StaticModel");

    // 特效挂在战斗房上：敌人死掉、节点移走时特效还能播完。
    private static Node2D? Layer()
    {
        if (NCombatRoom.Instance is not { } room)
        {
            return null;
        }

        if (room.GetNodeOrNull<Node2D>("GohanEnemyFx") is { } layer)
        {
            return layer;
        }

        layer = new Node2D { Name = "GohanEnemyFx", ZIndex = 50 };
        room.AddChild(layer);
        return layer;
    }

    private static Texture2D Tex(string folder, string name) =>
        ResourceLoader.Load<Texture2D>($"res://Gohan/Images/Monsters/{folder}/{name}.png");

    private static Vector2 Center(Sprite2D s) => s.ToGlobal(s.GetRect().GetCenter());
    private static Vector2 Foot(Sprite2D s) => s.ToGlobal(new Vector2(s.GetRect().GetCenter().X, s.GetRect().End.Y));
    private static float Height(Sprite2D s) => s.GetRect().Size.Y * s.GlobalScale.Y;
    private static float Width(Sprite2D s) => s.GetRect().Size.X * s.GlobalScale.X;

    // 立绘里的相对位置（0~1，左上为原点）转全局坐标。
    private static Vector2 At(Sprite2D s, float x, float y)
    {
        var r = s.GetRect();
        return s.ToGlobal(r.Position + new Vector2(r.Size.X * x, r.Size.Y * y));
    }

    private static IEnumerable<NCreature> Players() =>
        NCombatRoom.Instance?.CreatureNodes.Where(n => n.Entity.IsPlayer && n.Entity.IsAlive) ?? [];

    private static Vector2 Chest(NCreature n) => n.VfxSpawnPosition;
    private static Vector2 GroundOf(NCreature n) => n.GetBottomOfHitbox();

    private static void Shake(ShakeStrength strength, ShakeDuration duration, bool hitStop = false) =>
        GohanCombatPresentation.PlayImpactFeedback(strength, duration, hitStop);

    /// <summary>换姿势图，hold 秒后换回 idle（期间如果又换了别的就不动）。</summary>
    internal static void Pose(Creature creature, string folder, string pose, string idle, float hold = 0.7f)
    {
        if (Sprite(creature) is not { } s)
        {
            return;
        }

        var tex = Tex(folder, pose);
        s.Texture = tex;
        GohanEnemyFx.After(s, hold, () =>
        {
            if (s.Texture == tex)
            {
                s.Texture = Tex(folder, idle);
            }
        });
    }

    internal static void SetPose(Creature creature, string folder, string pose)
    {
        if (Sprite(creature) is { } s)
        {
            s.Texture = Tex(folder, pose);
        }
    }

    internal static void Enter(Creature creature, float breath = 1f)
    {
        if (Sprite(creature) is { } s)
        {
            GohanEnemyFx.Breathe(s, breath, creature.SlotName?.Length % 3 * 0.2f ?? 0f);
        }

        if (GohanModConfig.DisableEnemyLines)
        {
            return;
        }

        var voice = creature.Monster switch
        {
            MajinBuu => "majin_buu",
            CellMax => "cell_max",
            // 三只共用一段群声，只由中间那只触发。
            CellJr when creature.SlotName == CellJrElite.BlastOpeningSlot => "cell_jr",
            _ => null,
        };
        if (voice != null && Layer() is { } layer)
        {
            GohanEnemyFx.After(layer, 0.6f, () =>
            {
                PlayIntroVoice(layer, voice);
                if (creature.Monster is MajinBuu)
                {
                    var speaker = new LocString("monsters", "GOHANMOD-MAJIN_BUU.name").GetRawText();
                    GohanLineCaption.Show(speaker, UiLoc("GOHANMOD-BUU_INTRO_LINE"), GohanEnemyFx.BuuPink,
                        2.4f, LocManager.Instance?.Language ?? "eng");
                }
            });
        }
    }

    private static void PlayIntroVoice(Node layer, string name)
    {
        if (ResourceLoader.Load<AudioStream>($"res://Gohan/Audio/voice/intro_{name}.ogg") is not { } stream)
        {
            return;
        }

        var player = new AudioStreamPlayer { Stream = stream };
        layer.AddChild(player);
        player.Finished += player.QueueFree;
        player.Play();
    }

    internal static void Hurt(Creature creature)
    {
        if (Sprite(creature) is { } s)
        {
            GohanEnemyFx.Hurt(s);
        }
    }

    // ---------- 布欧 ----------

    internal static void BuuBelly(Creature buu)
    {
        if (Sprite(buu) is not { } s || Layer() is not { } layer)
        {
            return;
        }

        GohanEnemyFx.BellyBounce(s);
        GohanSfx.Play(layer, "dash", -8f, 0.12f);
        GohanEnemyFx.After(layer, 0.28f, () =>
        {
            foreach (var p in Players())
            {
                GohanEnemyFx.Burst(layer, Chest(p), new Color(1f, 0.85f, 0.9f), 160f);
            }

            GohanSfx.Play(layer, "hit_heavy", -4f);
            Shake(ShakeStrength.Medium, ShakeDuration.Short, true);
        });
    }

    internal static void BuuFlurry(Creature buu)
    {
        if (Sprite(buu) is not { } s || Layer() is not { } layer)
        {
            return;
        }

        GohanEnemyFx.Lunge(s, 60f, 0.7f);
        var fist = At(s, 0.12f, 0.45f);
        foreach (var p in Players())
        {
            for (var i = 0; i < 5; i++)
            {
                GohanEnemyFx.PunchStreak(layer, fist, Chest(p), new Color(1f, 0.82f, 0.4f), 0.08f + i * 0.13f);
                GohanSfx.Play(layer, "hit_light", -9f, 0.17f + i * 0.13f);
            }
        }
    }

    internal static void BuuAngry(Creature buu)
    {
        if (Sprite(buu) is not { } s || Layer() is not { } layer)
        {
            return;
        }

        GohanEnemyFx.Jitter(s, 0.6f, 6f);
        GohanEnemyFx.Steam(layer, [At(s, 0.48f, 0.05f), At(s, 0.22f, 0.32f), At(s, 0.8f, 0.32f)], 0.9f);
        GohanEnemyFx.Aura(layer, s, new Color(1f, 0.3f, 0.35f), 0.6f);
        GohanSfx.Play(layer, "rage_quake", -8f);
        GohanEnemyFx.After(layer, 0.28f, () =>
        {
            foreach (var p in Players())
            {
                GohanEnemyFx.Burst(layer, Chest(p), new Color(1f, 0.45f, 0.5f), 130f);
            }

            GohanSfx.Play(layer, "hit_heavy", -6f);
            Shake(ShakeStrength.Weak, ShakeDuration.Short);
        });
    }

    /// <summary>糖果/巧克力：触角射出粉色光线打中那张手牌，冒一团粉烟。不是本机玩家的手牌就只在布欧身上闪一下。</summary>
    internal static void BuuSweetBeam(Creature buu, CardModel card)
    {
        if (Sprite(buu) is not { } s || Layer() is not { } layer)
        {
            return;
        }

        var antenna = At(s, 0.5f, 0.04f);
        GohanEnemyFx.Burst(layer, antenna, GohanEnemyFx.BuuPink, 70f);
        GohanSfx.Play(layer, "ki_blast", -10f);
        if (CardPos(card, layer) is { } target)
        {
            GohanEnemyFx.Zap(layer, antenna, target, GohanEnemyFx.BuuPink, 12f);
            GohanEnemyFx.After(layer, 0.14f, () => GohanEnemyFx.SmokeBurst(layer, target, new Color(1f, 0.7f, 0.86f), 90f, 8));
        }
    }

    internal static void BuuTransform(Creature buu)
    {
        if (Sprite(buu) is not { } s || Layer() is not { } layer)
        {
            return;
        }

        var center = Center(s);
        GohanEnemyFx.SmokeBurst(layer, center, new Color(1f, 0.6f, 0.8f), Width(s) * 1.1f, 14);
        GohanEnemyFx.FlashSilhouette(layer, s, Colors.White, 0.5f, 1.12f);
        GohanEnemyFx.Burst(layer, center, GohanEnemyFx.BuuPink, Height(s) * 0.7f);
        GohanSfx.Play(layer, "beast_pulse", -4f);
        Shake(ShakeStrength.Strong, ShakeDuration.Normal);
        s.Texture = Tex("Buu", "super_stand");
        s.Scale = s.HasMeta("gh_scale") ? s.GetMeta("gh_scale").AsVector2() : s.Scale;
    }

    internal static void BuuBlast(Creature buu)
    {
        if (Sprite(buu) is not { } s || Layer() is not { } layer)
        {
            return;
        }

        GohanEnemyFx.Lunge(s, 30f, 0.6f);
        var palm = At(s, 0.08f, 0.32f);
        foreach (var p in Players())
        {
            for (var i = 0; i < 4; i++)
            {
                GohanEnemyFx.Projectile(layer, palm, Chest(p) + new Vector2(0f, (i - 1.5f) * 22f), GohanEnemyFx.BuuPink, 56f, 0.22f, i * 0.14f);
                GohanSfx.Play(layer, "ki_blast", -8f, i * 0.14f);
            }
        }
    }

    /// <summary>吸收：粉色黏体伸到每张剩余手牌把它拖回来，布欧闪一下变强。</summary>
    internal static void BuuAbsorb(Creature buu, IEnumerable<CardModel> cards)
    {
        if (Sprite(buu) is not { } s || Layer() is not { } layer)
        {
            return;
        }

        SetPose(buu, "Buu", "super_absorb");
        var from = At(s, 0.3f, 0.2f);
        var spots = cards.Select(c => CardPos(c, layer)).OfType<Vector2>().ToArray();
        GohanEnemyFx.AbsorbGoo(layer, from, spots.Length > 0 ? spots : Players().Select(Chest).ToArray());
        GohanSfx.Play(layer, "phantom", -6f);
        GohanEnemyFx.After(layer, 0.6f + spots.Length * 0.05f, () =>
        {
            if (GodotObject.IsInstanceValid(s))
            {
                GohanEnemyFx.FlashSilhouette(layer, s, GohanEnemyFx.BuuPink, 0.45f, 1.08f);
                s.Texture = Tex("Buu", "super_stand");
            }

            GohanSfx.Play(layer, "power_card", -6f);
        });
    }

    internal static void BuuStrike(Creature buu)
    {
        if (Sprite(buu) is not { } s || Layer() is not { } layer)
        {
            return;
        }

        GohanEnemyFx.Lunge(s, 130f, 0.15f);
        GohanEnemyFx.After(layer, 0.12f, () =>
        {
            foreach (var p in Players())
            {
                GohanEnemyFx.Burst(layer, Chest(p), GohanEnemyFx.BuuPink, 150f);
            }

            GohanSfx.Play(layer, "hit_heavy", -5f);
            Shake(ShakeStrength.Medium, ShakeDuration.Short, true);
        });
    }

    internal static void BuuKamehameha(Creature buu)
    {
        if (Sprite(buu) is not { } s || Layer() is not { } layer)
        {
            return;
        }

        var hands = At(s, 0.1f, 0.5f);
        GohanEnemyFx.Burst(layer, hands, new Color(0.85f, 0.4f, 1f), 120f);
        GohanSfx.Play(layer, "beam_charge", -8f);
        foreach (var p in Players())
        {
            var style = new GohanBeamFx.Style(new Color(0.9f, 0.35f, 0.95f), new Color(1f, 0.88f, 1f), 150f, 0.18f, 0.32f, 0.25f, 0.8f);
            GohanEnemyFx.After(layer, 0.22f, () => GohanBeamFx.Play(layer, hands, Chest(p), style, end =>
            {
                if (end)
                {
                    Shake(ShakeStrength.Medium, ShakeDuration.Short, true);
                }
            }));
        }

        GohanSfx.Play(layer, "ki_wave", -5f, 0.22f);
    }

    // ---------- 沙鲁 Max ----------

    internal static void CellStomp(Creature cell)
    {
        if (Sprite(cell) is not { } s || Layer() is not { } layer)
        {
            return;
        }

        GohanEnemyFx.HeavyDrop(s, 50f, 0.05f);
        GohanEnemyFx.After(layer, 0.32f, () =>
        {
            GohanEnemyFx.GroundImpact(layer, Foot(s) + new Vector2(-Width(s) * 0.2f, 0f), new Color(1f, 0.85f, 0.6f), 260f);
            foreach (var p in Players())
            {
                GohanEnemyFx.GroundImpact(layer, GroundOf(p), new Color(1f, 0.85f, 0.6f), 140f);
            }

            GohanSfx.Play(layer, "rage_quake", -3f);
            Shake(ShakeStrength.Strong, ShakeDuration.Short, true);
        });
    }

    internal static void CellCharge(Creature cell)
    {
        if (Sprite(cell) is not { } s || Layer() is not { } layer)
        {
            return;
        }

        GohanEnemyFx.StopPulse(s);
        GohanEnemyFx.Pulse(s, GohanEnemyFx.CellViolet, Width(s) * 1.3f, 0.6f);
        GohanEnemyFx.Aura(layer, s, GohanEnemyFx.CellViolet, 0.8f);
        GohanSfx.Play(layer, "orb_charge", -5f);
        Shake(ShakeStrength.Weak, ShakeDuration.Normal);
    }

    internal static void CellSlam(Creature cell)
    {
        if (Sprite(cell) is not { } s || Layer() is not { } layer)
        {
            return;
        }

        GohanEnemyFx.StopPulse(s);
        GohanEnemyFx.HeavyDrop(s, 90f, 0.09f);
        GohanEnemyFx.After(layer, 0.38f, () =>
        {
            var ground = Foot(s) + new Vector2(-Width(s) * 0.25f, 0f);
            GohanEnemyFx.ScreenFlash(layer, new Color(1f, 0.95f, 1f, 0.75f), 0.35f);
            GohanEnemyFx.GroundImpact(layer, ground, GohanEnemyFx.CellViolet, 420f);
            var reach = Players().Select(p => ground.X - GroundOf(p).X).DefaultIfEmpty(900f).Max() + 200f;
            GohanEnemyFx.Shockwave(layer, ground, reach, GohanEnemyFx.CellViolet);
            GohanSfx.Play(layer, "saiba_boom", -2f);
            GohanSfx.Play(layer, "rage_quake", -2f, 0.05f);
            Shake(ShakeStrength.TooMuch, ShakeDuration.Normal, true);
        });
    }

    internal static void CellStaggered(Creature cell)
    {
        if (Sprite(cell) is not { } s || Layer() is not { } layer)
        {
            return;
        }

        GohanEnemyFx.StopPulse(s);
        s.Texture = Tex("CellMax", "stand");
        GohanEnemyFx.Stagger(s);
        GohanEnemyFx.StunStars(layer, At(s, 0.42f, 0.02f), 1.6f);
        GohanSfx.Play(layer, "stun_stars", -5f);
    }

    // 血量打空：换成鼓胀的自爆立绘，橙光急促脉动、身体发抖。立绘还没到位时退回蓄力图。
    internal static void CellAboutToBlow(Creature cell)
    {
        if (Sprite(cell) is not { } s || Layer() is not { } layer)
        {
            return;
        }

        GohanEnemyFx.StopPulse(s);
        s.Texture = ResourceLoader.Exists("res://Gohan/Images/Monsters/CellMax/self_destruct.png")
            ? Tex("CellMax", "self_destruct")
            : Tex("CellMax", "charge");
        GohanEnemyFx.Pulse(s, CellBlast, Width(s) * 1.5f, 0.32f);
        GohanEnemyFx.Aura(layer, s, CellBlast, 1.2f);
        GohanEnemyFx.Stagger(s);
        GohanSfx.Play(layer, "orb_charge", -3f);
        Shake(ShakeStrength.Medium, ShakeDuration.Normal);
    }

    internal static void CellExplode(Creature cell)
    {
        if (Sprite(cell) is not { } s || Layer() is not { } layer)
        {
            return;
        }

        GohanEnemyFx.StopPulse(s);
        var center = Center(s);
        GohanEnemyFx.ScreenFlash(layer, new Color(1f, 0.92f, 0.75f, 0.9f), 0.6f);
        GohanStoryFx.SelfDestruct(layer, center, Width(s) * 3.2f, s.ZIndex);
        GohanEnemyFx.Burst(layer, center, CellBlast, Width(s) * 2.2f);
        foreach (var p in Players())
        {
            GohanEnemyFx.GroundImpact(layer, GroundOf(p), CellBlast, 220f);
        }
        GohanSfx.Play(layer, "saiba_boom", 0f);
        GohanSfx.Play(layer, "rage_quake", -2f, 0.08f);
        Shake(ShakeStrength.TooMuch, ShakeDuration.Long, true);
        GohanEnemyFx.After(layer, 0.12f, () =>
        {
            if (GodotObject.IsInstanceValid(s))
            {
                s.Visible = false;
            }
        });
    }

    private static readonly Color CellBlast = new(1f, 0.62f, 0.2f);

    // ---------- 达普拉 ----------

    private static string UiLoc(string key) => new LocString("gameplay_ui", key).GetRawText();

    internal static void DaburaEnter(Creature dabura)
    {
        Enter(dabura);
        if (Layer() is not { } layer)
        {
            return;
        }

        var lang = LocManager.Instance?.Language ?? "eng";
        var tipDelay = 0.6f;
        if (!GohanModConfig.DisableEnemyLines)
        {
            var speaker = UiLoc("GOHANMOD-DABURA_INTRO_NAME");
            var line = UiLoc("GOHANMOD-DABURA_INTRO_LINE");
            GohanEnemyFx.After(layer, 0.6f, () =>
            {
                PlayIntroVoice(layer, "dabura");
                GohanLineCaption.Show(speaker, line, GohanEnemyFx.DaburaRed, 2.4f, lang);
            });
            // 等第一条字幕淡出后再播玩法提示，避免叠在一起。
            tipDelay += 0.35f + Mathf.Clamp(line.Length * 0.06f, 0.4f, 1.2f) + 2.4f + 0.6f + 0.15f;
        }

        var tipSpeaker = UiLoc("GOHANMOD-DABURA_TIP_NAME");
        var tipLine = UiLoc("GOHANMOD-DABURA_TIP_LINE");
        GohanEnemyFx.After(layer, tipDelay, () =>
            GohanLineCaption.Show(tipSpeaker, tipLine, new Color(0.95f, 0.82f, 0.42f), 2.8f, lang));
    }

    internal static void DaburaSpit(Creature dabura)
    {
        if (Sprite(dabura) is not { } s || Layer() is not { } layer)
        {
            return;
        }

        var mouth = At(s, 0.3f, 0.12f);
        foreach (var p in Players())
        {
            GohanEnemyFx.StoneSpit(layer, mouth, Chest(p));
        }

        GohanSfx.Play(layer, "debuff", -6f, 0.3f);
    }

    internal static void Petrify(CardModel card)
    {
        if (Layer() is { } layer && CardPos(card, layer) is { } at)
        {
            GohanEnemyFx.StoneDust(layer, at, 80f);
            GohanSfx.Play(layer, "fear_shiver", -10f);
        }
    }

    internal static void DaburaSword(Creature dabura)
    {
        if (Sprite(dabura) is not { } s || Layer() is not { } layer)
        {
            return;
        }

        GohanEnemyFx.Lunge(s, 120f, 0.12f);
        GohanSfx.Play(layer, "sweep", -5f, 0.06f);
        GohanEnemyFx.After(layer, 0.12f, () =>
        {
            foreach (var p in Players())
            {
                GohanEnemyFx.Slash(layer, Chest(p), 170f, new Color(0.85f, 0.9f, 1f));
            }

            GohanSfx.Play(layer, "hit_heavy", -5f);
            Shake(ShakeStrength.Medium, ShakeDuration.Short, true);
        });
    }

    internal static void DaburaPower(Creature dabura)
    {
        if (Sprite(dabura) is { } s && Layer() is { } layer)
        {
            GohanEnemyFx.Aura(layer, s, GohanEnemyFx.DaburaRed, 1.1f);
            GohanEnemyFx.FlashSilhouette(layer, s, GohanEnemyFx.DaburaRed, 0.4f);
            GohanSfx.Play(layer, "power_card", -5f);
            GohanEnemyFx.After(layer, 0.24f, () =>
            {
                foreach (var p in Players())
                {
                    GohanEnemyFx.Burst(layer, Chest(p), GohanEnemyFx.DaburaRed, 145f);
                }

                GohanSfx.Play(layer, "hit_heavy", -6f);
                Shake(ShakeStrength.Weak, ShakeDuration.Short);
            });
        }
    }

    internal static void DaburaFlame(Creature dabura, int hits)
    {
        if (Sprite(dabura) is not { } s || Layer() is not { } layer)
        {
            return;
        }

        var mouth = At(s, 0.3f, 0.12f);
        var flameColor = new Color(1f, 0.32f, 0.12f);
        var count = Math.Max(1, hits);
        foreach (var p in Players())
        {
            for (var i = 0; i < count; i++)
            {
                var spread = (i - (count - 1) * 0.5f) * 18f;
                GohanEnemyFx.Projectile(layer, mouth, Chest(p) + new Vector2(0f, spread), flameColor, 54f, 0.22f, i * 0.1f);
                GohanSfx.Play(layer, "ki_blast", -8f, i * 0.1f);
            }
        }
    }

    // ---------- 小沙鲁 ----------

    internal static void CellJrKick(Creature jr)
    {
        if (Sprite(jr) is not { } s || Layer() is not { } layer || Players().FirstOrDefault() is not { } target)
        {
            return;
        }

        GohanEnemyFx.DashTo(s, GroundOf(target) + new Vector2(0f, 0f) + (s.GlobalPosition - Foot(s)), 0.3f);
        GohanSfx.Play(layer, "dash", -9f);
        for (var i = 0; i < 2; i++)
        {
            var delay = 0.14f + i * 0.14f;
            GohanEnemyFx.After(layer, delay, () =>
            {
                GohanEnemyFx.Burst(layer, Chest(target) + new Vector2(GD.Randf() * 30f, -20f + GD.Randf() * 40f), new Color(1f, 0.9f, 0.5f), 90f);
                GohanSfx.Play(layer, "hit_light", -7f);
            });
        }
    }

    internal static void CellJrBlast(Creature jr)
    {
        if (Sprite(jr) is not { } s || Layer() is not { } layer)
        {
            return;
        }

        GohanEnemyFx.Lunge(s, 30f, 0.3f);
        foreach (var p in Players())
        {
            GohanEnemyFx.Projectile(layer, At(s, 0.1f, 0.5f), Chest(p), GohanEnemyFx.KiBlue, 64f, 0.26f);
        }

        GohanSfx.Play(layer, "ki_blast", -6f);
    }

    internal static void CellJrEnraged(Creature jr)
    {
        if (Sprite(jr) is { } s && Layer() is { } layer)
        {
            GohanEnemyFx.FlashSilhouette(layer, s, new Color(1f, 0.25f, 0.2f), 0.5f, 1.1f);
            GohanEnemyFx.Jitter(s, 0.4f, 7f);
        }
    }

    // ---------- 工具 ----------

    // 手牌只存在于本机界面；别的玩家的牌找不到节点，返回 null。
    private static Vector2? CardPos(CardModel card, Node2D layer)
    {
        if (NPlayerHand.Instance?.GetCard(card) is not { } node || !node.IsInsideTree())
        {
            return null;
        }

        var screen = node.GetGlobalTransformWithCanvas() * (node.Size * 0.5f);
        return layer.GetCanvasTransform().AffineInverse() * screen;
    }
}
