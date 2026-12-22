using GohanMod.GohanCode.Pets;
using GohanMod.GohanCode.Potential;
using GohanMod.GohanCode.Powers;
using MegaCrit.Sts2.Core.Entities.Creatures;

namespace GohanMod.GohanCode.Forms;

/// <summary>
/// 战斗和表现层通过这里查询形态。普通觉醒由 PotentialTrackerPower 同步，高阶形态由对应 Power 的应用和移除钩子切换。
/// 形态加成在 GohanBalance 的能力段。
/// </summary>
public static class GohanFormState
{
    public static bool IsCellSuperSaiyan2(Creature creature) =>
        creature?.HasPower<CellSuperSaiyan2Power>() == true;

    public static bool IsUltimate(Creature creature) =>
        creature?.HasPower<UltimateFormPower>() == true;

    public static bool IsBeast(Creature creature) =>
        creature?.HasPower<BeastFormPower>() == true;

    public static bool IsWearingSaiyamanSuit(Creature creature) =>
        creature?.HasPower<SaiyamanSuitPower>() == true;

    /// <summary>是否处于会覆盖常规觉醒超赛加成的高阶变身（沙鲁超二 / 神饭 / 野兽）。</summary>
    public static bool HasMajorTransform(Creature creature) =>
        IsCellSuperSaiyan2(creature) || IsUltimate(creature) || IsBeast(creature);

    public static Creature GetAliveGoten(Creature gohan) =>
        gohan?.Player?.PlayerCombatState?.Pets
            .FirstOrDefault(static pet => pet.IsAlive && pet.Monster is GotenPet && pet.HasPower<GotenGuardPower>());

    public static bool IsGotenPresent(Creature gohan) => GetAliveGoten(gohan) != null;

    public static bool IsGotenSuperSaiyan(Creature gohan) =>
        GetAliveGoten(gohan)?.HasPower<GotenSuperSaiyanPower>() == true;

    public static bool HasGotenDiedThisCombat(Creature gohan) =>
        PotentialTrackerPower.HasGotenDiedThisCombat(gohan);
}
