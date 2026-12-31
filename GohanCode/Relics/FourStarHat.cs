using GohanMod.GohanCode.Growth;
using GohanMod.GohanCode.Potential;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace GohanMod.GohanCode.Relics;

/// <summary>
/// 四星球帽子和 Z 剑展示年龄、成长进度、学识、锻炼与成年路线。
/// 潜力追踪器与成长数据均独立挂在悟饭本人，帽子被事件换走时不会失效。
/// </summary>
public class FourStarHat : GohanRelic
{
    private const string PotentialKey = "Potential";

    public override RelicRarity Rarity => RelicRarity.Starter;
    protected override string ArtName => "four_star_hat";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar(PotentialKey, GohanBalance.FourStarHatStartingPotential),
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromPower<PotentialPower>(),
    ];

    public override async Task BeforeCombatStartLate()
    {
        var creature = Owner?.Creature;
        if (creature == null)
        {
            return;
        }

        Flash();
        await PotentialPower.AddAsync(
            new ThrowingPlayerChoiceContext(),
            creature,
            DynamicVars[PotentialKey].IntValue,
            null);
    }

    internal void PopulateGrowthDescriptionArgs(LocString description)
    {
        if (!IsMutable || Owner == null)
        {
            description.Add("InRun", 0);
            description.Add("Age", 0);
            description.Add("Growth", "");
            description.Add("Study", 0);
            description.Add("Train", 0);
            description.Add("Route", 0);
            description.Add("Pending", 0);
            description.Add("PendingName", "");
            return;
        }

        var age = GohanGrowth.GetAge(Owner);
        description.Add("InRun", 1);
        description.Add("Age", (int)age);
        description.Add("Growth", GrowthText(age));
        description.Add("Study", GohanGrowth.GetBaseStudy(Owner));
        description.Add("Train", GohanGrowth.GetTrain(Owner));
        description.Add("Route", (int)GohanGrowth.GetRoute(Owner));
        var pending = GohanGrowth.GetPendingBonus(Owner);
        description.Add("Pending", (int)pending);
        description.Add("PendingName", pending == GohanGrowthBonus.None ? "" : new LocString("gameplay_ui", pending.LocKey() + "_TITLE").GetRawText());
    }

    private string GrowthText(GohanAge age)
    {
        if (age == GohanAge.Adult || Owner.RunState == null)
        {
            return "";
        }

        // 胜利时进度已清零，战后选择结算前仍显示满格。
        var pending = GohanGrowth.GetPendingGrowthChecks(Owner) > 0;
        if (!pending && GohanGrowth.HasReachedGrowthLimit(Owner, Owner.RunState.CurrentActIndex))
        {
            return new LocString("relics", "GOHANMOD-FOUR_STAR_HAT.grown").GetRawText();
        }

        var text = new LocString("relics", "GOHANMOD-FOUR_STAR_HAT.growth");
        text.Add("Progress", pending ? GohanBalance.GrowthProgressPerStage : GohanGrowth.GetGrowthProgress(Owner));
        text.Add("Goal", GohanBalance.GrowthProgressPerStage);
        text.Add("Elite", GohanBalance.EliteGrowthProgress);
        text.Add("Boss", GohanBalance.BossGrowthProgress);
        return text.GetFormattedText();
    }
}

/// <summary>
/// <see cref="RelicModel.DynamicDescription"/> 为非虚属性；通过 Postfix 向当次新创建的临时 LocString 注入实时成长参数，
/// 既不改动任何模型状态，又能保证存档读档、联机同步与战后成长后悬浮框即时刷新且双版本兼容。
/// </summary>
[HarmonyPatch(typeof(RelicModel), nameof(RelicModel.DynamicDescription), MethodType.Getter)]
internal static class FourStarHatDescriptionPatch
{
    [HarmonyPostfix]
    private static void Postfix(RelicModel __instance, LocString __result)
    {
        if (__instance is FourStarHat hat && __result != null)
        {
            hat.PopulateGrowthDescriptionArgs(__result);
        }
    }
}
