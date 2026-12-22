using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;

namespace GohanMod.GohanCode.Powers;

public sealed class GotenSuperSaiyanPower : CustomPowerModel
{
    public override PowerInstanceType InstanceType => PowerInstanceType.None;
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;

    public override string CustomPackedIconPath =>
        GohanAssets.PowerIconOrFallback("goten_super_saiyan", ModelDb.Power<StrengthPower>().PackedIconPath);

    public override string CustomBigIconPath =>
        GohanAssets.PowerBigIconOrFallback("goten_super_saiyan", ModelDb.Power<StrengthPower>().ResolvedBigIconPath);
}
