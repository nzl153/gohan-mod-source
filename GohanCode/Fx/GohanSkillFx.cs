using Godot;

namespace GohanMod.GohanCode.Fx;

/// <summary>技能牌的小反馈：和立绘同颗粒的像素序列帧，挂在立绘下面，跟着朝向翻。只依赖 Godot。</summary>
public static class GohanSkillFx
{
    public enum Cue
    {
        Defend, Breath, Homework, HomeworkAwakened, Teaching, Glasses, Courage,
        Flight, FlightAwakened, HoldGround,
        Anger, Battered, Nagging, Endure, EndureAwakened, Hesitation, LetGo, SavePiccolo, Shaking, TremblingFist,
        AllyOfJustice, ApplyKnowledge, DoubleLife, EnragedPotential, ExtremeTraining, FaceWithin, FutureReversal,
        Notebook, PerfectScore, ZFighters, KnowledgeIsPower, RisingTears,
        CalmDown, ChangeOfHeart, ClassNotes, Thesis, ThesisAwakened, FearToFury, FlashBy, Focus,
        Concentrate, ConcentrateAwakened, GreatApe, GreatSaiyaman, HoldOn, Library, MakeUpMind,
        ProtectFriends, Rest, SenseKi, Sidestep, StrongerInBattle, TimidPersistence, TogetherNow,
        TrainingJourney, Wilderness, Trajectory, KiFeint, SonOfGoku, InOneBreath, PanicBlast,
    }

    private const string Dir = "res://Gohan/Images/Vfx/skill/";
    private const float FeetY = 300f;

    public static (string Pose, float Hold, bool Charge) Timing(Cue cue) => cue switch
    {
        Cue.Breath => ("stand", 0.9f, false),
        Cue.Homework => ("beam_charge", 1.0f, false),
        Cue.HomeworkAwakened => ("transform", 0.9f, true),
        Cue.Glasses => ("beam_charge", 0.75f, false),
        Cue.Flight => ("stand", 0.9f, false),
        Cue.FlightAwakened => ("transform", 0.8f, true),
        // 安静的牌：不集气，不起气焰。
        Cue.Nagging or Cue.Hesitation or Cue.LetGo or Cue.CalmDown or Cue.ChangeOfHeart or Cue.Rest
            or Cue.FlashBy or Cue.Sidestep or Cue.HoldOn => ("stand", 0.95f, false),
        Cue.Shaking or Cue.SavePiccolo or Cue.TimidPersistence => ("stand", 0.9f, false),
        Cue.Battered => ("hurt", 0.5f, false),
        Cue.ClassNotes or Cue.Notebook or Cue.Library or Cue.Thesis or Cue.PerfectScore or Cue.ApplyKnowledge
            or Cue.SenseKi or Cue.Trajectory or Cue.KiFeint => ("beam_charge", 1.0f, false),
        Cue.PanicBlast => ("attack", 0.7f, false),
        Cue.KnowledgeIsPower or Cue.ThesisAwakened or Cue.StrongerInBattle or Cue.RisingTears => ("transform", 0.95f, true),
        Cue.Concentrate or Cue.Focus or Cue.TremblingFist or Cue.InOneBreath or Cue.FaceWithin
            or Cue.DoubleLife or Cue.FutureReversal or Cue.Endure => ("charge", 1.0f, false),
        _ => ("charge", 1.1f, true),
    };

    // 格挡、害怕、减益自己有声音，这里不重复。
    public static (string Name, float Db, float Delay)[] Sounds(Cue cue) => cue switch
    {
        Cue.Breath or Cue.CalmDown => [("breath", -4f, 0.12f)],
        Cue.Homework or Cue.Library => [("pages", -6f, 0f)],
        Cue.HomeworkAwakened or Cue.KnowledgeIsPower or Cue.ThesisAwakened => [("pages", -4f, 0f), ("ki_wave", -14f, 0.08f)],
        Cue.ClassNotes or Cue.Notebook => [("page_turn", -5f, 0.05f)],
        Cue.Thesis or Cue.ApplyKnowledge or Cue.Trajectory => [("chalk", -6f, 0.05f)],
        Cue.PerfectScore => [("scribble", -4f, 0f)],
        Cue.Glasses => [("glint", -6f, 0.3f)],
        Cue.Focus => [("ki_gather", -6f, 0f), ("glint", -8f, 0.5f)],
        Cue.Teaching or Cue.Nagging or Cue.AllyOfJustice or Cue.DoubleLife or Cue.FaceWithin or Cue.FutureReversal
            or Cue.GreatSaiyaman or Cue.TogetherNow or Cue.ProtectFriends or Cue.ZFighters => [("appear", -4f, 0f)],
        Cue.SavePiccolo => [("sweat", -8f, 0f), ("appear", -4f, 0.1f)],
        Cue.Courage or Cue.Anger or Cue.StrongerInBattle or Cue.ConcentrateAwakened => [("ki_wave", -10f, 0f)],
        Cue.EnragedPotential or Cue.HoldGround or Cue.EndureAwakened => [("rage_quake", -11f, 0f)],
        Cue.ExtremeTraining or Cue.HoldOn => [("steam", -5f, 0f)],
        Cue.Battered or Cue.Endure => [("hit_light", -10f, 0f)],
        Cue.Hesitation or Cue.TimidPersistence => [("sweat", -6f, 0f)],
        Cue.Shaking => [("fear_shiver", -10f, 0f)],
        Cue.LetGo or Cue.ChangeOfHeart or Cue.MakeUpMind => [("gust", -3f, 0f)],
        Cue.FearToFury => [("gust", -4f, 0f), ("ki_wave", -11f, 0.3f)],
        Cue.Rest or Cue.TrainingJourney or Cue.Wilderness => [("leaves", -3f, 0f)],
        Cue.RisingTears => [("tears_rise", -5f, 0f), ("ki_wave", -12f, 0.38f)],
        Cue.Flight => [("gust", -6f, 0f)],
        Cue.FlightAwakened or Cue.FlashBy or Cue.Sidestep => [("dash", -10f, 0f)],
        Cue.SenseKi => [("ki_sense", -5f, 0f)],
        Cue.Concentrate or Cue.TremblingFist or Cue.KiFeint or Cue.SonOfGoku => [("ki_gather", -6f, 0f)],
        Cue.InOneBreath => [("inhale", -4f, 0f), ("breath", -4f, 0.55f)],
        Cue.GreatApe => [("ape_roar", -6f, 0.1f)],
        _ => [],
    };

    // 左镜片左上角（627 画布、以中心为原点），按每个形态的 beam_charge 立绘量出来的。
    private static Vector2 EyeOffset(string formKey) => formKey switch
    {
        "01_namek" => new Vector2(5.5f, -64.5f),
        "02_cell_base" => new Vector2(-7.5f, -122.5f),
        "03_cell_ss1" => new Vector2(-7.5f, -122.5f),
        "04_cell_ss2" => new Vector2(-8.5f, -122.5f),
        "07_saiyaman" => new Vector2(-4.5f, -221.5f),
        "08_super_train" => new Vector2(5.5f, -205.5f),
        "09_super_train_ss1" => new Vector2(3.5f, -205.5f),
        "10_scholar" => new Vector2(4.5f, -208.5f),
        "11_scholar_ss1" => new Vector2(0.5f, -207.5f),
        "12_ultimate_orange" => new Vector2(1.5f, -206.5f),
        "12_ultimate_purple" => new Vector2(1.5f, -208.5f),
        "13_beast" => new Vector2(1.5f, -133.5f),
        "14_future_base" => new Vector2(8.5f, -229.5f),
        "15_future_ss1" => new Vector2(7.5f, -228.5f),
        _ => new Vector2(-0.5f, -222.5f),
    };

    public static void Play(Sprite2D model, Cue cue, string formKey)
    {
        switch (cue)
        {
            case Cue.Defend:
                Sheet(model, Guard, new Vector2(150, -20));
                Sheet(model, Kick, new Vector2(60, FeetY), delay: 0.05f);
                Sheet(model, Kick, new Vector2(-70, FeetY - 8), mirror: true, behind: true, delay: 0.08f);
                break;
            case Cue.Breath:
                Sheet(model, Exhale, new Vector2(26, -206), fps: 20f);
                break;
            case Cue.Homework:
                Sheet(model, PagesBack, new Vector2(0, FeetY), behind: true);
                Sheet(model, PagesFront, new Vector2(0, FeetY));
                break;
            case Cue.HomeworkAwakened:
                Sheet(model, RingBack, new Vector2(0, FeetY), behind: true);
                Sheet(model, BurstBack, new Vector2(0, FeetY), behind: true);
                Sheet(model, BurstFront, new Vector2(0, FeetY));
                Sheet(model, RingFront, new Vector2(0, FeetY));
                break;
            case Cue.Teaching:
                GohanMentorFx.Play(model, Dir + "piccolo.png");
                break;
            case Cue.Glasses:
                // 立绘自己戴着眼镜或面罩的，只闪一下镜片。
                var lens = formKey is "07_saiyaman" or "08_super_train" or "10_scholar" ? Glint : Glasses;
                Sheet(model, lens, EyeOffset(formKey), delay: 0.1f);
                break;
            case Cue.Courage:
                Sheet(model, Surge, new Vector2(0, FeetY), behind: true);
                Sheet(model, RingFront, new Vector2(0, FeetY));
                break;
            case Cue.Flight:
                Sheet(model, RingBack, new Vector2(0, FeetY), behind: true);
                Sheet(model, RingFront, new Vector2(0, FeetY));
                GohanLift.Play(model, 60f, 0.28f, 0.34f);
                break;
            case Cue.FlightAwakened:
                Sheet(model, Kick, new Vector2(-30, FeetY), mirror: true, behind: true);
                Sheet(model, Kick, new Vector2(30, FeetY), behind: true, delay: 0.04f);
                Sheet(model, RingFront, new Vector2(0, FeetY));
                GohanLift.Play(model, 105f, 0.14f, 0.36f);
                break;
            case Cue.HoldGround:
                Sheet(model, Quake, new Vector2(0, FeetY), behind: true);
                Sheet(model, Kick, new Vector2(95, FeetY), behind: true, delay: 0.03f);
                Sheet(model, Kick, new Vector2(-95, FeetY), mirror: true, behind: true);
                break;
            default:
                PlayMore(model, cue, formKey);
                break;
        }
    }

    private static void PlayMore(Sprite2D model, Cue cue, string formKey)
    {
        var feet = new Vector2(0, FeetY);
        var head = EyeOffset(formKey) + new Vector2(10, -12);
        var chest = new Vector2(0, head.Y + (FeetY - head.Y) * 0.25f);
        var hands = chest + new Vector2(105, 45);
        switch (cue)
        {
            case Cue.Anger:
                Sheet(model, SurgeRed, feet, behind: true);
                KickBoth(model, 70);
                break;
            case Cue.EnragedPotential:
                Sheet(model, Scuff, chest, behind: true);
                Sheet(model, SurgeRed, feet, behind: true, delay: 0.12f);
                Sheet(model, Quake, feet, behind: true, delay: 0.12f);
                break;
            case Cue.Battered:
                Sheet(model, Scuff, chest, behind: true);
                Sheet(model, InflowGold, chest, behind: true, delay: 0.28f);
                break;
            case Cue.Nagging:
                Mentor(model, "chichi", -150, 1.0f);
                Sheet(model, Sweat, head, delay: 0.3f);
                break;
            case Cue.SavePiccolo:
                Sheet(model, Sweat, head);
                Mentor(model, "piccolo", -165, 1.2f, delay: 0.12f);
                break;
            case Cue.Endure:
                Sheet(model, Guard, new Vector2(150, -20));
                Sheet(model, Scuff, chest + new Vector2(40, 20), behind: true, delay: 0.08f);
                break;
            case Cue.EndureAwakened:
                Sheet(model, Guard, new Vector2(150, -20));
                Sheet(model, Quake, feet, behind: true);
                KickBoth(model, 90);
                break;
            case Cue.Hesitation:
                Sheet(model, Sweat, head);
                GohanSway.Shiver(model, 0.3f);
                break;
            case Cue.LetGo:
                Sheet(model, Scraps, feet);
                break;
            case Cue.Shaking:
                Sheet(model, SurgeInk, feet, behind: true);
                Sheet(model, Sweat, head);
                GohanSway.Shiver(model, 0.6f);
                break;
            case Cue.TremblingFist:
                Sheet(model, Inflow, chest, behind: true);
                GohanSway.Shiver(model, 0.5f);
                break;
            case Cue.AllyOfJustice:
                Sheet(model, Wind, feet, behind: true);
                Ghost(model, "07_saiyaman", -175);
                Ghost(model, "goten", 165);
                break;
            case Cue.GreatSaiyaman:
                Ghost(model, "07_saiyaman", -175);
                Sheet(model, RingBack, feet, behind: true);
                Sheet(model, RingFront, feet);
                break;
            case Cue.DoubleLife:
                // 背靠背站着的另一个自己：平时是赛亚超人，正穿着那身时换成学生。
                Ghost(model, formKey == "07_saiyaman" ? "05_highschool" : "07_saiyaman", -125, mirror: true);
                break;
            case Cue.FaceWithin:
                Ghost(model, "01_namek", 185, mirror: true);
                Sheet(model, RippleBack, feet, behind: true);
                Sheet(model, RippleFront, feet);
                break;
            case Cue.FutureReversal:
                Ghost(model, "14_future_base", -165);
                Sheet(model, Wind, feet, mirror: true, behind: true);
                break;
            case Cue.ApplyKnowledge:
                Sheet(model, Formula, chest, behind: true, upright: true);
                Sheet(model, Guard, new Vector2(150, -20), delay: 0.45f);
                break;
            case Cue.ExtremeTraining:
                Sheet(model, Steam, chest, behind: true);
                Sheet(model, Quake, feet, behind: true);
                break;
            case Cue.ClassNotes:
                Sheet(model, Book, hands);
                break;
            case Cue.Notebook:
                Sheet(model, Book, hands);
                Sheet(model, Formula, chest, behind: true, upright: true, delay: 0.12f);
                break;
            case Cue.Library:
                Sheet(model, PagesBack, feet, behind: true);
                Sheet(model, Book, hands);
                Sheet(model, PagesFront, feet, delay: 0.05f);
                break;
            case Cue.KnowledgeIsPower:
                Sheet(model, Surge, feet, behind: true, delay: 0.15f);
                Sheet(model, BurstBack, feet, behind: true);
                Sheet(model, BurstFront, feet);
                break;
            case Cue.Thesis:
                Sheet(model, Formula, chest, behind: true, upright: true);
                break;
            case Cue.ThesisAwakened:
                Sheet(model, Formula, chest, upright: true);
                Sheet(model, BurstBack, feet, behind: true);
                Sheet(model, RingFront, feet);
                break;
            case Cue.PerfectScore:
                Sheet(model, Exam, hands + new Vector2(45, -60), upright: true);
                break;
            case Cue.Trajectory:
                Sheet(model, Chalk, hands);
                break;
            case Cue.ZFighters:
                Mentor(model, "piccolo", -150, 1.2f);
                Mentor(model, "vegeta", -290, 1.0f, delay: 0.07f);
                Mentor(model, "krillin", 185, 0.82f, delay: 0.14f);
                break;
            case Cue.TogetherNow:
                Mentor(model, "krillin", -150, 0.82f);
                Sheet(model, Wind, feet, behind: true);
                break;
            case Cue.ProtectFriends:
                Mentor(model, "krillin", -150, 0.82f);
                Sheet(model, Guard, new Vector2(150, -20), delay: 0.1f);
                KickBoth(model, 80);
                break;
            case Cue.GreatApe:
                Mentor(model, "ape", -80, 1.5f);
                Sheet(model, SurgeRed, feet, behind: true, delay: 0.15f);
                Sheet(model, Quake, feet, behind: true);
                break;
            case Cue.RisingTears:
                Sheet(model, Tears, head + new Vector2(10, 15));
                Sheet(model, Surge, feet, behind: true, delay: 0.35f);
                break;
            case Cue.CalmDown:
                Sheet(model, Exhale, head + new Vector2(16, 28), fps: 20f);
                Sheet(model, RippleBack, feet, behind: true);
                Sheet(model, RippleFront, feet);
                break;
            case Cue.ChangeOfHeart:
                Sheet(model, Wind, feet);
                break;
            case Cue.Rest:
                Sheet(model, Leaves, feet, fps: 20f);
                Sheet(model, Exhale, head + new Vector2(16, 28), fps: 20f, delay: 0.2f);
                break;
            case Cue.TrainingJourney:
                Sheet(model, Leaves, feet);
                Sheet(model, Kick, feet + new Vector2(-40, 0), mirror: true, behind: true);
                break;
            case Cue.Wilderness:
                Ghost(model, "01_namek", -150);
                Sheet(model, Leaves, feet, delay: 0.08f);
                break;
            case Cue.FearToFury:
                Sheet(model, Scraps, feet);
                Sheet(model, Surge, feet, behind: true, delay: 0.3f);
                break;
            case Cue.MakeUpMind:
                Sheet(model, Wind, feet, behind: true);
                Sheet(model, RingFront, feet, delay: 0.1f);
                KickBoth(model, 60);
                break;
            case Cue.FlashBy:
                GohanSway.Dash(model, 330f);
                Sheet(model, Wind, feet + new Vector2(140, 0));
                Sheet(model, Kick, feet, mirror: true, behind: true);
                break;
            case Cue.Sidestep:
                GohanSway.Dash(model, -190f);
                Sheet(model, Kick, feet + new Vector2(20, 0), behind: true);
                break;
            case Cue.Focus:
                Sheet(model, Inflow, chest, behind: true);
                Sheet(model, Glint, EyeOffset(formKey), delay: 0.45f);
                break;
            case Cue.Concentrate:
                Sheet(model, Inflow, chest, behind: true);
                Sheet(model, RippleBack, feet, behind: true);
                Sheet(model, RippleFront, feet);
                break;
            case Cue.ConcentrateAwakened:
                Sheet(model, InflowGold, chest);
                Sheet(model, Quake, feet, behind: true);
                break;
            case Cue.SenseKi:
                Sheet(model, RippleBack, feet, behind: true);
                Sheet(model, RippleFront, feet);
                break;
            case Cue.KiFeint:
                Sheet(model, Inflow, hands, fps: 30f);
                break;
            case Cue.SonOfGoku:
                Sheet(model, Guard, new Vector2(150, -20));
                Sheet(model, InflowGold, chest, behind: true);
                break;
            case Cue.HoldOn:
                Sheet(model, Steam, chest, behind: true);
                Sheet(model, Sweat, head, delay: 0.1f);
                break;
            case Cue.StrongerInBattle:
                Sheet(model, Scuff, chest, behind: true);
                Sheet(model, Surge, feet, behind: true, delay: 0.1f);
                Sheet(model, Steam, chest, behind: true, delay: 0.25f);
                break;
            case Cue.TimidPersistence:
                Sheet(model, Sweat, head);
                Sheet(model, Guard, new Vector2(150, -20), delay: 0.2f);
                GohanSway.Shiver(model, 0.3f);
                break;
            case Cue.InOneBreath:
                Sheet(model, Inflow, head + new Vector2(20, 30), behind: true, fps: 30f);
                Sheet(model, Exhale, head + new Vector2(16, 28), delay: 0.5f);
                break;
            case Cue.PanicBlast:
                Sheet(model, Sweat, head);
                break;
        }
    }

    private static void KickBoth(Sprite2D model, float apart)
    {
        Sheet(model, Kick, new Vector2(apart, FeetY), behind: true, delay: 0.03f);
        Sheet(model, Kick, new Vector2(-apart, FeetY), mirror: true, behind: true);
    }

    private static void Mentor(Sprite2D model, string name, float x, float scale, float delay = 0f) =>
        GohanMentorFx.Play(model, Dir + name + ".png", x, scale, delay: delay);

    private static void Ghost(Sprite2D model, string form, float x, bool mirror = false) =>
        GohanMentorFx.Play(model, $"res://Gohan/Images/Combat/{form}/stand.png", x, 1f, mirror);

    /// <summary>捡石头：转着圈飞出去，砸中碎开。pixel 是立绘一格像素在场上的大小。</summary>
    public static void ThrowRock(Node2D layer, Vector2 from, Vector2 to, float pixel, Action onHit)
    {
        var rock = new Sprite2D
        {
            Texture = GD.Load<Texture2D>(Dir + "rock.png"),
            TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
            Hframes = 8,
            Scale = Vector2.One * pixel,
            ZIndex = 36,
        };
        layer.AddChild(rock);
        rock.GlobalPosition = from;
        const float flight = 0.34f;
        var lift = Mathf.Max(70f, from.DistanceTo(to) * 0.16f);
        var tween = rock.CreateTween();
        tween.TweenMethod(Callable.From<float>(t =>
        {
            rock.GlobalPosition = from.Lerp(to, t) + new Vector2(0f, -lift * 4f * t * (1f - t));
            rock.Frame = (int)(t * 14f) % 8;
        }), 0f, 1f, flight);
        tween.TweenCallback(Callable.From(() =>
        {
            rock.SelfModulate = Colors.Transparent;
            onHit?.Invoke();
            Sheet(rock, Rubble with { Pixel = 1f }, Vector2.Zero, mirror: to.X < from.X);
        }));
        tween.TweenInterval(0.6f);
        tween.TweenCallback(Callable.From(rock.QueueFree));
    }

    // Anchor：这一格里对准落点的像素。
    private readonly record struct Strip(string File, int Frames, int Columns, Vector2 Anchor, float Pixel = 3f);

    private static readonly Strip Kick = new("dust_kick", 11, 11, new(12, 55));
    private static readonly Strip RingBack = new("ring_back", 14, 14, new(120, 62));
    private static readonly Strip RingFront = new("ring_front", 14, 14, new(120, 62));
    private static readonly Strip Exhale = new("breath", 19, 19, new(14, 42));
    private static readonly Strip Guard = new("guard", 10, 10, new(52, 85));
    private static readonly Strip Surge = new("surge", 16, 9, new(75, 240));
    private static readonly Strip Quake = new("quake", 19, 7, new(125, 86));
    private static readonly Strip PagesBack = new("pages_calm_back", 22, 8, new(95, 224));
    private static readonly Strip PagesFront = new("pages_calm_front", 23, 8, new(95, 224));
    private static readonly Strip BurstBack = new("pages_burst_back", 22, 8, new(95, 224));
    private static readonly Strip BurstFront = new("pages_burst_front", 22, 8, new(95, 224));
    private static readonly Strip Glint = new("glint", 14, 14, new(30, 36), 2f);
    private static readonly Strip Glasses = new("glasses", 17, 17, new(30, 36), 2f);
    private static readonly Strip SurgeRed = new("surge_red", 16, 9, new(75, 240));
    private static readonly Strip SurgeInk = new("surge_ink", 16, 9, new(75, 240));
    private static readonly Strip RippleBack = new("ripple_back", 20, 7, new(130, 38));
    private static readonly Strip RippleFront = new("ripple_front", 21, 7, new(130, 38));
    private static readonly Strip Wind = new("wind", 17, 7, new(135, 222));
    private static readonly Strip Leaves = new("leaves", 18, 7, new(135, 222));
    private static readonly Strip Scraps = new("scraps", 16, 7, new(135, 222));
    private static readonly Strip Sweat = new("sweat", 13, 13, new(60, 50));
    private static readonly Strip Steam = new("steam", 23, 8, new(70, 128));
    private static readonly Strip Scuff = new("scuff", 11, 7, new(100, 85));
    private static readonly Strip Inflow = new("inflow", 18, 7, new(135, 110));
    private static readonly Strip InflowGold = new("inflow_gold", 18, 7, new(135, 110));
    private static readonly Strip Tears = new("tears", 24, 9, new(45, 158));
    private static readonly Strip Book = new("book", 25, 9, new(50, 62));
    private static readonly Strip Exam = new("exam", 26, 10, new(46, 50));
    private static readonly Strip Chalk = new("chalk", 22, 6, new(14, 80));
    private static readonly Strip Formula = new("formula", 26, 6, new(125, 90));
    private static readonly Strip Rubble = new("rubble", 11, 11, new(60, 55));

    // upright：带字的图，朝哪边都不能翻成反字。
    private static void Sheet(Sprite2D model, Strip strip, Vector2 at, bool mirror = false, bool behind = false, float delay = 0f, float fps = 24f, bool upright = false)
    {
        var flip = upright ? model.GetGlobalTransform().Determinant() < 0f : model.FlipH != mirror;
        var rows = (strip.Frames + strip.Columns - 1) / strip.Columns;
        var texture = GD.Load<Texture2D>(Dir + strip.File + ".png");
        var cell = new Vector2(texture.GetWidth() / strip.Columns, texture.GetHeight() / rows);
        var sprite = new Sprite2D
        {
            Texture = texture,
            TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
            Hframes = strip.Columns,
            Vframes = rows,
            Centered = false,
            FlipH = flip,
            Offset = new Vector2(flip ? strip.Anchor.X - cell.X : -strip.Anchor.X, -strip.Anchor.Y),
            Scale = Vector2.One * strip.Pixel,
            Position = new Vector2(model.FlipH ? -at.X : at.X, at.Y),
            ShowBehindParent = behind,
            Visible = false,
        };
        model.AddChild(sprite);
        var tween = sprite.CreateTween();
        tween.TweenInterval(delay + 0.001f);
        tween.TweenCallback(Callable.From(sprite.Show));
        tween.TweenMethod(Callable.From<float>(f => sprite.Frame = Mathf.Min((int)f, strip.Frames - 1)), 0f, (float)strip.Frames, strip.Frames / fps);
        tween.TweenCallback(Callable.From(sprite.QueueFree));
    }
}

/// <summary>舞空术离地：只挪贴图偏移，不碰节点位置，和呼吸、前冲互不干扰。连着打就接着当前高度重来。</summary>
public sealed partial class GohanLift : Node
{
    private const string NodeName = "GohanLift";

    public static void Play(Sprite2D model, float height, float up, float down)
    {
        model.GetNodeOrNull<GohanLift>(NodeName)?.Free();
        var lift = new GohanLift { Name = NodeName };
        model.AddChild(lift);
        var tween = lift.CreateTween();
        tween.TweenProperty(model, "offset:y", -height, up).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
        tween.TweenProperty(model, "offset:y", -height * 0.9f, 0.3f).SetTrans(Tween.TransitionType.Sine);
        tween.TweenProperty(model, "offset:y", 0f, down).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        tween.TweenCallback(Callable.From(lift.QueueFree));
    }
}

/// <summary>横向的小动作：发抖、闪身。同样只挪贴图偏移。</summary>
public sealed partial class GohanSway : Node
{
    private const string NodeName = "GohanSway";

    public static void Shiver(Sprite2D model, float seconds)
    {
        var (sway, tween) = Begin(model);
        tween.TweenMethod(Callable.From<float>(t => model.Offset = model.Offset with { X = (int)(t * 26f) % 2 == 0 ? 3f : -3f }), 0f, seconds, seconds);
        End(model, sway, tween, 0.03f);
    }

    // 一步闪出去再回来，原地和半路各留一个残影。
    public static void Dash(Sprite2D model, float distance)
    {
        var (sway, tween) = Begin(model);
        var signed = model.FlipH ? -distance : distance;
        var start = model.Offset.X;
        for (var i = 0; i < 3; i++)
        {
            var ghost = GohanFxKit.CopyLook(model);
            ghost.TextureFilter = CanvasItem.TextureFilterEnum.Nearest;
            ghost.Offset = model.Offset with { X = start + signed * i * 0.3f };
            ghost.ShowBehindParent = true;
            ghost.SelfModulate = new Color(0.62f, 0.72f, 0.86f, 0f);
            model.AddChild(ghost);
            var fade = ghost.CreateTween();
            fade.TweenInterval(i * 0.035f + 0.001f);
            fade.TweenProperty(ghost, "self_modulate:a", 0.62f - i * 0.12f, 0.01f);
            fade.TweenProperty(ghost, "self_modulate:a", 0f, 0.42f).SetTrans(Tween.TransitionType.Quad);
            fade.TweenCallback(Callable.From(ghost.QueueFree));
        }

        tween.TweenProperty(model, "offset:x", signed, 0.11f).SetTrans(Tween.TransitionType.Expo).SetEase(Tween.EaseType.Out);
        tween.TweenInterval(0.3f);
        End(model, sway, tween, 0.22f);
    }

    private static (GohanSway, Tween) Begin(Sprite2D model)
    {
        model.GetNodeOrNull<GohanSway>(NodeName)?.Free();
        var sway = new GohanSway { Name = NodeName };
        model.AddChild(sway);
        return (sway, sway.CreateTween());
    }

    private static void End(Sprite2D model, GohanSway sway, Tween tween, float seconds)
    {
        tween.TweenProperty(model, "offset:x", 0f, seconds).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        tween.TweenCallback(Callable.From(sway.QueueFree));
    }
}

/// <summary>比克的教导：师父抱臂站在身后，像素一格一格聚起来，停一拍再被风吹散。</summary>
public static class GohanMentorFx
{
    private static Shader _shader;

    public static void Play(Sprite2D model, string path, float x = -165f, float scale = 1.2f, bool mirror = false, float delay = 0f)
    {
        _shader ??= new Shader
        {
            Code = """
                shader_type canvas_item;
                uniform float show = 0.0;
                uniform float gone = 0.0;
                uniform float facing = 1.0;
                float hash(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }
                float soft(vec2 p) {
                    vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f);
                    return mix(mix(hash(i), hash(i + vec2(1, 0)), f.x), mix(hash(i + vec2(0, 1)), hash(i + vec2(1, 1)), f.x), f.y);
                }
                void fragment() {
                    vec2 size = 1.0 / TEXTURE_PIXEL_SIZE;
                    vec2 cell = floor(UV * size / 3.0);
                    // 脸朝右时风从右往左吹，散的时候从迎风侧开始、整行整行地被扯走。
                    float across = facing > 0.0 ? 1.0 - UV.x : UV.x;
                    float grain = soft(cell * vec2(0.10, 0.22)) * 0.7 + hash(cell) * 0.3;
                    float leave = smoothstep(0.0, 0.55, gone * 1.55 - across * 0.75 - grain * 0.25);
                    vec2 uv = UV + vec2(facing * floor(leave * grain * 46.0) * 3.0 / size.x, floor(leave * 12.0 * grain) * 3.0 / size.y);
                    vec4 c = texture(TEXTURE, uv);
                    float come = step(grain * 0.8 + UV.y * 0.2, show * 1.02);
                    float keep = step(leave, 0.15 + grain * 0.85);
                    // 压进背景里：略暗、偏冷，别抢悟饭。
                    float l = dot(c.rgb, vec3(0.3, 0.59, 0.11));
                    vec3 tone = mix(c.rgb, mix(vec3(0.05, 0.05, 0.12), vec3(0.72, 0.78, 0.90), l), 0.30) * 0.80;
                    COLOR = vec4(tone, step(0.5, c.a) * come * keep * (1.0 - smoothstep(0.80, 1.0, UV.y) * 0.75));
                }
                """,
        };
        var facing = model.FlipH ? -1f : 1f;
        var material = new ShaderMaterial { Shader = _shader };
        material.SetShaderParameter("facing", facing);
        var mentor = new Sprite2D
        {
            Texture = GD.Load<Texture2D>(path),
            TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
            Material = material,
            FlipH = model.FlipH != mirror,
            Scale = Vector2.One * scale,
            Position = new Vector2(x * facing, 292f - 300f * scale),
            ShowBehindParent = true,
        };
        model.AddChild(mentor);
        var tween = mentor.CreateTween();
        tween.TweenInterval(delay + 0.001f);
        tween.TweenMethod(Callable.From<float>(v => material.SetShaderParameter("show", v)), 0f, 1f, 0.28f);
        tween.TweenInterval(0.5f);
        tween.TweenMethod(Callable.From<float>(v => material.SetShaderParameter("gone", v)), 0f, 1f, 0.5f);
        tween.TweenCallback(Callable.From(mentor.QueueFree));
    }
}
