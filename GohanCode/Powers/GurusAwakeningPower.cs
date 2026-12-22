using BaseLib.Abstracts;
using GohanMod.GohanCode.Potential;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace GohanMod.GohanCode.Powers;

/// <summary>额外抽牌和回合潜力由各自的引擎钩子结算。</summary>
public sealed class GurusAwakeningPower : CustomPowerModel
{
    private const string TotalPotentialKey = "TotalPotential";
    private const string TotalDrawKey = "TotalDraw";

    public override PowerInstanceType InstanceType => PowerInstanceType.None;
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override string CustomPackedIconPath => GohanAssets.PowerIcon("gurus_awakening");
    public override string CustomBigIconPath => GohanAssets.PowerBigIcon("gurus_awakening");

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar(TotalPotentialKey, GohanBalance.GurusAwakeningPotentialPerTurn),
        new DynamicVar(TotalDrawKey, GohanBalance.GurusAwakeningDrawPerTurn),
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromPower<PotentialPower>(),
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

    public override decimal ModifyHandDraw(Player player, decimal count)
    {
        if (player != Owner.Player)
        {
            return count;
        }

        return count + Amount * GohanBalance.GurusAwakeningDrawPerTurn;
    }

    public override Task AfterModifyingHandDraw()
    {
        Flash();
        return Task.CompletedTask;
    }

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player != Owner.Player)
        {
            return;
        }

        Flash();
        await PotentialPower.AddAsync(
            choiceContext,
            Owner,
            Amount * GohanBalance.GurusAwakeningPotentialPerTurn,
            null);
    }

    private void SyncTotalVars()
    {
        DynamicVars[TotalPotentialKey].BaseValue = Amount * GohanBalance.GurusAwakeningPotentialPerTurn;
        DynamicVars[TotalDrawKey].BaseValue = Amount * GohanBalance.GurusAwakeningDrawPerTurn;
    }
}
