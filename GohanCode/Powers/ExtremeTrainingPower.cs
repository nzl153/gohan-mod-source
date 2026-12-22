using BaseLib.Abstracts;
using GohanMod.GohanCode.Potential;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace GohanMod.GohanCode.Powers;

/// <summary>
/// 极限修行：觉醒牌（及双态觉醒面）不再扣潜力（接进 <see cref="Cards.GohanCardRules"/>），改为每回合结束固定扣除。
/// </summary>
public sealed class ExtremeTrainingPower : CustomPowerModel
{
    private const string PotentialLossKey = "PotentialLoss";

    public override PowerInstanceType InstanceType => PowerInstanceType.None;
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;

    public override string CustomPackedIconPath => GohanAssets.PowerIcon("extreme_training");
    public override string CustomBigIconPath => GohanAssets.PowerBigIcon("extreme_training");

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar(PotentialLossKey, GohanBalance.ExtremeTrainingEndTurnPotentialLoss),
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromPower<PotentialPower>(),
    ];

    internal void NotifyTriggered() => Flash();

    public override async Task BeforeSideTurnEnd(
        PlayerChoiceContext choiceContext,
        CombatSide side,
        IEnumerable<Creature> participants)
    {
        if (side != CombatSide.Player || !participants.Contains(Owner))
        {
            return;
        }

        Flash();
        await PotentialPower.SpendAsync(choiceContext, Owner, GohanBalance.ExtremeTrainingEndTurnPotentialLoss, null);
    }
}
