using BaseLib.Abstracts;
using GohanMod.GohanCode.Potential;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace GohanMod.GohanCode.Powers;

public sealed class UnyieldingPower : CustomPowerModel
{
    public override PowerInstanceType InstanceType => PowerInstanceType.None;
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override string CustomPackedIconPath => GohanAssets.PowerIcon("unyielding");
    public override string CustomBigIconPath => GohanAssets.PowerBigIcon("unyielding");

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromPower<PotentialPower>(),
        HoverTipFactory.FromPower<StrengthPower>(),
    ];

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player != Owner.Player || !Owner.IsAlive)
        {
            return;
        }

        Flash();
        await CreatureCmd.Damage(
            choiceContext,
            Owner,
            GohanBalance.UnyieldingHpLossPerTurn * Amount,
            ValueProp.Unblockable | ValueProp.Unpowered,
            Owner,
            null,
            null);
        if (!Owner.IsAlive || !CombatManager.Instance.IsInProgress)
        {
            return;
        }

        await PowerCmd.Apply<StrengthPower>(choiceContext, Owner, Amount, Owner, null);
        await PotentialPower.AddAsync(choiceContext, Owner, GohanBalance.UnyieldingPotentialPerTurn * Amount, null);
    }
}
