using BaseLib.Abstracts;
using GohanMod.GohanCode.Growth;
using GohanMod.GohanCode.Potential;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace GohanMod.GohanCode.Powers;

public sealed class PerfectScorePower : CustomPowerModel
{
    public override PowerInstanceType InstanceType => PowerInstanceType.None;
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;

    public override string CustomPackedIconPath => GohanAssets.PowerIcon("perfect_score");
    public override string CustomBigIconPath => GohanAssets.PowerBigIcon("perfect_score");

    public override async Task AfterDamageGiven(
        PlayerChoiceContext choiceContext,
        Creature dealer,
        DamageResult result,
        ValueProp props,
        Creature target,
        CardModel cardSource)
    {
        var byOwner = dealer == Owner || cardSource?.Owner == Owner.Player;
        if (!byOwner
            || target == null
            || target.Side == Owner.Side
            || !result.WasTargetKilled
            || !target.Powers.All(static p => p.ShouldOwnerDeathTriggerFatal())
            || Owner.Player == null
            || PotentialTrackerPower.HasTriggeredPerfectScoreThisCombat(Owner))
        {
            return;
        }

        PotentialTrackerPower.MarkPerfectScoreTriggered(Owner);
        Flash();
        GohanGrowth.AddStudyFromCombat(Owner.Player, GohanBalance.PerfectScoreStudyPerKill);
        await PowerCmd.Remove(this);
    }
}
