using BaseLib.Abstracts;
using GohanMod.GohanCode.Growth;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace GohanMod.GohanCode.Powers;

/// <summary>
/// 学者的眼镜：每回合多抽等量张牌；学识 ≥ 20 时能量上限再 +等量（走 <see cref="GohanGrowth.GetStudy"/>，自动兼容「知识就是力量」）。
/// </summary>
public sealed class ScholarsGlassesPower : CustomPowerModel
{
    private const string StudyThresholdKey = "StudyThreshold";

    public override PowerInstanceType InstanceType => PowerInstanceType.None;
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override string CustomPackedIconPath => GohanAssets.PowerIcon("scholars_glasses");
    public override string CustomBigIconPath => GohanAssets.PowerBigIcon("scholars_glasses");

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar(StudyThresholdKey, GohanBalance.ScholarsGlassesStudyThreshold),
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.ForEnergy(this),
    ];

    public override decimal ModifyHandDraw(Player player, decimal count)
    {
        if (player != Owner.Player)
        {
            return count;
        }

        return count + Amount * GohanBalance.ScholarsGlassesDrawPerTurn;
    }

    public override Task AfterModifyingHandDraw()
    {
        Flash();
        return Task.CompletedTask;
    }

    public override decimal ModifyMaxEnergy(Player player, decimal amount)
    {
        if (player != Owner.Player
            || GohanGrowth.GetStudy(player) < GohanBalance.ScholarsGlassesStudyThreshold)
        {
            return amount;
        }

        return amount + Amount * GohanBalance.ScholarsGlassesEnergyBonus;
    }
}
