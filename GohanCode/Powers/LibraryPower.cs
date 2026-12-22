using BaseLib.Abstracts;
using GohanMod.GohanCode.Future;
using GohanMod.GohanCode.Potential;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.HoverTips;

namespace GohanMod.GohanCode.Powers;

public sealed class LibraryPower : CustomPowerModel
{
    public override PowerInstanceType InstanceType => PowerInstanceType.None;
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override string CustomPackedIconPath => GohanAssets.PowerIcon("library");
    public override string CustomBigIconPath => GohanAssets.PowerBigIcon("library");

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromPower<PotentialPower>(),
    ];

    public override decimal ModifyHandDraw(Player player, decimal count)
    {
        if (player != Owner.Player || GohanFuture.IsActive(Owner) || PotentialPower.IsAwakened(Owner))
        {
            return count;
        }

        return count + Amount;
    }

    public override Task AfterModifyingHandDraw()
    {
        Flash();
        return Task.CompletedTask;
    }
}
