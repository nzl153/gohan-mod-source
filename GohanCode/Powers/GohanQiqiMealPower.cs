using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace GohanMod.GohanCode.Powers;

public sealed class GohanQiqiMealPower : CustomPowerModel
{
    public override PowerInstanceType InstanceType => PowerInstanceType.None;
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override string CustomPackedIconPath => GohanAssets.PowerIcon("gohan_qiqi_meal");
    public override string CustomBigIconPath => GohanAssets.PowerBigIcon("gohan_qiqi_meal");

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player != Owner.Player || Amount <= 0 || !Owner.IsAlive)
        {
            return;
        }

        Flash();
        await CreatureCmd.Heal(Owner, Amount);
        await PowerCmd.Decrement(this);
    }
}
