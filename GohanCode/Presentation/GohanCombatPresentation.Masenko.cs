using Godot;
using GohanMod.GohanCode.Fx;
using MegaCrit.Sts2.Core.Entities.Creatures;

namespace GohanMod.GohanCode.Presentation;

// 爆裂魔闪光：懦弱面龟派气功姿势笔直平推；觉醒面双手举过头聚球、光柱冲天、闪光砸向敌群、头上转晕星。
public static partial class GohanCombatPresentation
{
    private const float BurstOrbSeconds = 0.45f;
    private const float BurstOrbHold = 0.1f;
    private const float SkyFallDelay = 0.4f;

    /// <summary>觉醒面等光柱冲天、闪光砸下再击晕。</summary>
    public const float BurstAwakenedHitSeconds = BurstOrbSeconds + BurstOrbHold + SkyFallDelay;

    private static readonly GohanBeamFx.Style BurstMasenkoBeam = new(
        new Color(1f, 0.62f, 0.08f), new Color(1f, 0.95f, 0.66f), 820f, 0.2f, 0.34f, 0.3f, 2.4f);

    // 举手图（627 画布、以中心为原点）掌心前上方，球心放这里。
    internal static Vector2 BurstOrbOffset(string formKey) => formKey switch
    {
        "01_namek" => new Vector2(78f, -120f),
        "02_cell_base" or "03_cell_ss1" or "04_cell_ss2" => new Vector2(60f, -265f),
        "05_highschool" or "06_highschool_ss1" => new Vector2(68f, -275f),
        "07_saiyaman" => new Vector2(66f, -308f),
        "08_super_train" or "09_super_train_ss1" => new Vector2(60f, -300f),
        "10_scholar" or "11_scholar_ss1" => new Vector2(46f, -265f),
        "12_ultimate_orange" or "12_ultimate_purple" => new Vector2(66f, -280f),
        "13_beast" => new Vector2(78f, -260f),
        "14_future_base" or "15_future_ss1" => new Vector2(8f, -312f),
        _ => new Vector2(66f, -280f),
    };

    private static void PlayBurstMasenko(GohanPresenter presenter, bool awakened, Creature target)
    {
        if (presenter.GetParent() is not Node2D layer || !GodotObject.IsInstanceValid(presenter.Model))
        {
            return;
        }

        if (!awakened)
        {
            presenter.HoldPose("kamehameha", BurstMasenkoBeam.Duration);
            PlayBeam(presenter, BurstMasenkoBeam, target);
            GohanSfx.Play(presenter, "burst_masenko", -4f);
            return;
        }

        var model = presenter.Model;
        presenter.HoldPose("masenko", BurstOrbSeconds + BurstOrbHold + BurstMasenkoBeam.Duration);
        presenter.Aura(GohanAuraPlayback.Charge);

        var offset = BurstOrbOffset(GohanFormVisuals.ResolveFormKey(presenter.Creature));
        if (model.FlipH)
        {
            offset.X = -offset.X;
        }

        var orb = model.ToGlobal(model.GetRect().GetCenter() + offset);
        GohanMasenkoFx.Orb(layer, orb, BodySize(model).Y * 0.11f, BurstOrbSeconds, BurstOrbHold);
        GohanSfx.Play(presenter, "orb_charge");

        var enemies = presenter.Creature.CombatState?.HittableEnemies.Where(static e => e.IsAlive).ToArray() ?? [];
        var feet = enemies.Select(EnemyFoot).Where(static p => p != null).Select(static p => p.Value).ToArray();
        // 头顶：从脚到中心再往上差不多同样远。
        var heads = enemies.Where(e => EnemyFoot(e) != null && EnemyCenter(e) != null)
            .Select(e => EnemyCenter(e).Value + (EnemyCenter(e).Value - EnemyFoot(e).Value) * 0.9f).ToArray();
        presenter.GetTree().CreateTimer(BurstOrbSeconds + BurstOrbHold).Timeout += () =>
        {
            if (!GodotObject.IsInstanceValid(layer))
            {
                return;
            }

            GohanSfx.Play(presenter, "burst_masenko", -4f);
            GohanBeamFx.Play(presenter, orb, orb + new Vector2(0f, -1400f), BurstMasenkoBeam, _ => { });
            if (feet.Length == 0)
            {
                return;
            }

            var minX = feet.Min(static p => p.X);
            var maxX = feet.Max(static p => p.X);
            GohanMasenkoFx.SkyFall(layer, new Vector2((minX + maxX) / 2f, 0f), (maxX - minX) / 2f + 170f, feet.Max(static p => p.Y), heads, SkyFallDelay);
            presenter.GetTree().CreateTimer(SkyFallDelay).Timeout += () =>
            {
                PlayUltimateBeamFeedback(endBurst: true);
                GohanSfx.Play(presenter, "stun_stars", -8f, 0.25f);
            };
        };
    }
}
