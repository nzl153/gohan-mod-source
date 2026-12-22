using BaseLib.Abstracts;
using GohanMod.GohanCode.Potential;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.ValueProps;

namespace GohanMod.GohanCode.Powers;

/// <summary>比克的教导：每回合开始，潜力少于觉醒门槛时 +潜力，否则获得格挡。</summary>
public sealed class PiccolosTeachingPower : CustomPowerModel
{
    public override PowerInstanceType InstanceType => PowerInstanceType.None;
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override string CustomPackedIconPath => GohanAssets.PowerIcon("piccolos_teaching");
    public override string CustomBigIconPath => GohanAssets.PowerBigIcon("piccolos_teaching");

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromPower<PotentialPower>(),
        HoverTipFactory.Static(StaticHoverTip.Block),
    ];

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player != Owner.Player || !Owner.IsAlive)
        {
            return;
        }

        Flash();
        if (PotentialPower.Get(Owner) < GohanBalance.AwakenThreshold)
        {
            await PotentialPower.AddAsync(choiceContext, Owner, Amount, null);
            return;
        }

        await CreatureCmd.GainBlock(Owner, GohanBalance.PiccolosTeachingBlock * Amount, ValueProp.Unpowered, null);
    }
}
