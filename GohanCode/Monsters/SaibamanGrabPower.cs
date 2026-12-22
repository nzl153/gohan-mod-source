using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Entities.Powers;

namespace GohanMod.GohanCode.Monsters;

/// <summary>栽培人抱住了你：下回合自爆。只是提示，自爆本身在怪物的下一招里。</summary>
public sealed class SaibamanGrabPower : CustomPowerModel
{
    public override PowerType Type => PowerType.Debuff;
    public override PowerStackType StackType => PowerStackType.Single;

    public override string CustomPackedIconPath => GohanAssets.PowerIcon("saibaman_grab");
    public override string CustomBigIconPath => GohanAssets.PowerBigIcon("saibaman_grab");
}
