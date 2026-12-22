using BaseLib.Abstracts;
using GohanMod.GohanCode.Cards.Token;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace GohanMod.GohanCode.Powers;

public sealed class FaceWithinPower : CustomPowerModel
{
    private const string TotalDrawKey = "TotalDraw";
    private const string TotalBlockKey = "TotalBlock";

    public override PowerInstanceType InstanceType => PowerInstanceType.None;
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override string CustomPackedIconPath => GohanAssets.PowerIcon("face_within");
    public override string CustomBigIconPath => GohanAssets.PowerBigIcon("face_within");

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar(TotalDrawKey, GohanBalance.FaceWithinDrawPerCourage),
        new DynamicVar(TotalBlockKey, GohanBalance.FaceWithinBlockPerCourage),
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.Static(StaticHoverTip.Block),
    ];

    public override Task AfterApplied(Creature applier, CardModel cardSource)
    {
        SyncTotalVars();
        return Task.CompletedTask;
    }

    public override Task AfterPowerAmountChanged(
        PlayerChoiceContext choiceContext,
        PowerModel power,
        decimal amount,
        Creature applier,
        CardModel cardSource)
    {
        if (power == this)
        {
            SyncTotalVars();
        }

        return Task.CompletedTask;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Card is not GohanCourage
            || cardPlay.Card.Owner != Owner.Player
            || !Owner.IsAlive
            || !CombatManager.Instance.IsInProgress)
        {
            return;
        }

        Flash();
        await CardPileCmd.Draw(choiceContext, Amount * GohanBalance.FaceWithinDrawPerCourage, Owner.Player);
        if (!Owner.IsAlive || !CombatManager.Instance.IsInProgress)
        {
            return;
        }

        await CreatureCmd.GainBlock(
            Owner,
            Amount * GohanBalance.FaceWithinBlockPerCourage,
            ValueProp.Unpowered,
            null,
            fast: true);
    }

    private void SyncTotalVars()
    {
        DynamicVars[TotalDrawKey].BaseValue = Amount * GohanBalance.FaceWithinDrawPerCourage;
        DynamicVars[TotalBlockKey].BaseValue = Amount * GohanBalance.FaceWithinBlockPerCourage;
    }
}
