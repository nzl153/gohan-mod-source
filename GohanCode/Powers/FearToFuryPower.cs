using BaseLib.Abstracts;
using GohanMod.GohanCode.Cards;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace GohanMod.GohanCode.Powers;

public sealed class FearToFuryPower : CustomPowerModel
{
    public override PowerInstanceType InstanceType => PowerInstanceType.None;
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override string CustomPackedIconPath => GohanAssets.PowerIcon("fear_to_fury");
    public override string CustomBigIconPath => GohanAssets.PowerBigIcon("fear_to_fury");

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player != Owner.Player || !Owner.IsAlive || !CombatManager.Instance.IsInProgress)
        {
            return;
        }

        if (await GohanFearHelper.TransformFearInHandToCourageAsync(player, Amount) > 0)
        {
            Flash();
        }
    }
}
