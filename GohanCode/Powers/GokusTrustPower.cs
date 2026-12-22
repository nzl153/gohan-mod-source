using BaseLib.Abstracts;
using GohanMod.GohanCode.Potential;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace GohanMod.GohanCode.Powers;

/// <summary>装上能力时立即让 PotentialTrackerPower 按新门槛重查爆发。</summary>
public sealed class GokusTrustPower : CustomPowerModel
{
    private const string ThresholdKey = "Threshold";

    public override PowerInstanceType InstanceType => PowerInstanceType.None;
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;

    public override string CustomPackedIconPath => GohanAssets.PowerIcon("gokus_trust");
    public override string CustomBigIconPath => GohanAssets.PowerBigIcon("gokus_trust");

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar(ThresholdKey, GohanBalance.GokusTrustBurstThreshold),
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromPower<PotentialPower>(),
    ];
}
