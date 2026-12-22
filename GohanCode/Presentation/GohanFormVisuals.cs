using Godot;
using GohanMod.GohanCode.Forms;
using GohanMod.GohanCode.Future;
using GohanMod.GohanCode.Growth;
using GohanMod.GohanCode.Potential;
using MegaCrit.Sts2.Core.Entities.Creatures;

namespace GohanMod.GohanCode.Presentation;

/// <summary>
/// 按年龄、路线、懦弱/觉醒决定战斗立绘用哪一套，只读状态，不改任何东西。
/// 立绘在 Gohan/Images/Combat/&lt;形态&gt;/&lt;姿势&gt;.png，627 画布、脚贴底。
/// </summary>
public static class GohanFormVisuals
{
    public static readonly Vector2 AlivePosition = new(0f, -121f);
    public static readonly Vector2 AliveScale = new(0.44f, 0.44f);
    // 所有形态都画满同一块 627 画布，按年龄放大，脚底保持在 AlivePosition 对应的位置。
    private static readonly float FeetY = AlivePosition.Y + 313.5f * AliveScale.Y;
    public static readonly Vector2 DeadPosition = new(0f, -100f);
    public static readonly Vector2 DeadScale = new(0.41f, 0.41f);

    private const string Root = "res://Gohan/Images/Combat/";
    private const string SaiyamanSs1Key = "07_saiyaman_ss1";
    internal const string LastHopeKey = "15_future_lasthope";

    public static string ResolveFormKey(Creature creature)
    {
        var player = creature.Player;
        var awakened = PotentialPower.IsAwakened(creature);
        switch (GohanFuture.GetStage(creature))
        {
            case GohanFutureStage.Base: return "14_future_base";
            case GohanFutureStage.SuperSaiyan: return "15_future_ss1";
            case GohanFutureStage.LastHope: return LastHopeKey;
        }

        if (GohanFormState.IsBeast(creature))
        {
            return "13_beast";
        }

        if (GohanFormState.IsUltimate(creature))
        {
            return GohanGrowth.GetRoute(player) == GohanRoute.Fighter ? "12_ultimate_purple" : "12_ultimate_orange";
        }

        if (GohanFormState.IsCellSuperSaiyan2(creature))
        {
            return "04_cell_ss2";
        }

        // 穿着赛亚超人装觉醒不换立绘，只把气焰换成金色。
        if (GohanFormState.IsWearingSaiyamanSuit(creature))
        {
            return awakened ? SaiyamanSs1Key : "07_saiyaman";
        }

        return GohanGrowth.GetAge(player) switch
        {
            GohanAge.Namek => "01_namek",
            GohanAge.Cell => awakened ? "03_cell_ss1" : "02_cell_base",
            _ => GohanGrowth.GetRoute(player) switch
            {
                GohanRoute.Scholar => awakened ? "11_scholar_ss1" : "10_scholar",
                GohanRoute.Fighter => awakened ? "09_super_train_ss1" : "08_super_train",
                _ => awakened ? "06_highschool_ss1" : "05_highschool",
            },
        };
    }

    internal static GohanAuraForm ResolveCurrentAura(Creature creature) => ResolveAuraForm(ResolveFormKey(creature));

    internal static GohanAuraForm ResolveAuraForm(string formKey) => formKey switch
    {
        // 锻炼线觉醒按设计算超二（同一张 09 立绘配闪电气焰）。
        "09_super_train_ss1" or "04_cell_ss2" or LastHopeKey => GohanAuraForm.SuperSaiyan2,
        "03_cell_ss1" or "06_highschool_ss1" or "11_scholar_ss1" or "15_future_ss1" or SaiyamanSs1Key => GohanAuraForm.SuperSaiyan1,
        "12_ultimate_orange" or "12_ultimate_purple" => GohanAuraForm.Ultimate,
        "13_beast" => GohanAuraForm.Beast,
        _ => GohanAuraForm.Base,
    };

    public static string ResolveDeathPath(Creature creature)
    {
        var player = creature.Player;
        var file = GohanFormVisuals.ResolveFormKey(creature) switch
        {
            "13_beast" or "12_ultimate_purple" => "d5_purple_gi",
            "12_ultimate_orange" => "d7_orange_gi",
            "07_saiyaman" or SaiyamanSs1Key => "d4_saiyaman",
            "04_cell_ss2" => "d2_cell",
            "14_future_base" or "15_future_ss1" or LastHopeKey => "d8_future",
            _ => GohanGrowth.GetAge(player) switch
            {
                GohanAge.Namek => "d1_namek",
                GohanAge.Cell => "d2_cell",
                _ => GohanGrowth.GetRoute(player) switch
                {
                    GohanRoute.Scholar => "d6_scholar",
                    GohanRoute.Fighter => "d5_purple_gi",
                    _ => "d3_highschool",
                },
            },
        };
        return $"{Root}death/{file}.png";
    }

    /// <summary>娜美克星小孩原尺寸，沙鲁期少年高一截，成年（含未来饭）接近卡卡罗特。</summary>
    public static float HeightFactor(string formKey) => formKey switch
    {
        "01_namek" => 1f,
        "02_cell_base" or "03_cell_ss1" or "04_cell_ss2" => 1.3f,
        // 野兽饭按整张立绘（含竖起的头发）和未来饭一样高，别比卡卡罗特大一圈。
        "13_beast" => 1.4f,
        "08_super_train" or "09_super_train_ss1" or "10_scholar" or "11_scholar_ss1" => 1.38f,
        "12_ultimate_orange" or "12_ultimate_purple" => 1.39f,
        _ => 1.35f,
    };

    public static Vector2 AliveScaleFor(string formKey) => AliveScale * HeightFactor(formKey);

    public static Vector2 AlivePositionFor(string formKey) =>
        new(AlivePosition.X, FeetY - 313.5f * AliveScale.Y * HeightFactor(formKey));

    public static bool IsSaiyaman(string formKey) => formKey is "07_saiyaman" or SaiyamanSs1Key;

    public static bool IsFuture(string formKey) => formKey is "14_future_base" or "15_future_ss1" or LastHopeKey;

    public static Texture2D Load(string formKey, string pose)
    {
        var folder = formKey switch
        {
            SaiyamanSs1Key => "07_saiyaman",
            LastHopeKey => "15_future_ss1",
            _ => formKey,
        };
        return ResourceLoader.Load<Texture2D>($"{Root}{folder}/{pose}.png");
    }
}
