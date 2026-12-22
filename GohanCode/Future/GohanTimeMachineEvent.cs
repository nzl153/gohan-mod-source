using BaseLib.Abstracts;
using Godot;
using GohanMod.GohanCode.Growth;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Runs;

namespace GohanMod.GohanCode.Future;

/// <summary>
/// 额外事件「时光机」：仅局内有悟饭时入池，仅悟饭可选第一项坐进时光机。
/// </summary>
public sealed class GohanTimeMachineEvent : CustomEventModel
{
    private const string MaxHpLossKey = "MaxHpLoss";
    private const string HealAmountKey = "HealAmount";

    public override string CustomInitialPortraitPath =>
        ResourceLoader.Exists(GohanAssets.TimeMachineEventPortrait)
            ? GohanAssets.TimeMachineEventPortrait
            : GohanAssets.CardPortrait("gohan_future_reversal");

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar(MaxHpLossKey, GohanBalance.TimeMachineEventMaxHpLoss),
        new DynamicVar(HealAmountKey, GohanBalance.TimeMachineEventHeal),
    ];

    public override bool IsAllowed(IRunState runState) =>
        runState.Players.Any(GohanGrowth.IsGohan);

    protected override IReadOnlyList<EventOption> GenerateInitialOptions()
    {
        return
        [
            new EventOption(
                    this,
                    GohanGrowth.IsGohan(Owner) ? EnterMachineAsync : null,
                    $"{Id.Entry}.pages.INITIAL.options.ENTER_MACHINE",
                    HoverTipFactory.FromRelic<TimeMachine>())
                .ThatDecreasesMaxHp(GohanBalance.TimeMachineEventMaxHpLoss),
            new EventOption(
                this,
                HelpBulmaAsync,
                $"{Id.Entry}.pages.INITIAL.options.HELP_BULMA"),
        ];
    }

    private async Task EnterMachineAsync()
    {
        var ctx = new ThrowingPlayerChoiceContext();
#if STS2_V113
        await CreatureCmd.LoseMaxHp(ctx, Owner.Creature, GohanBalance.TimeMachineEventMaxHpLoss, cardSource: null);
#else
        await CreatureCmd.LoseMaxHp(ctx, Owner.Creature, GohanBalance.TimeMachineEventMaxHpLoss, isFromCard: false);
#endif
        await RelicCmd.Obtain<TimeMachine>(Owner);
        SetEventFinished(PageDescription("ENTER_MACHINE"));
    }

    private async Task HelpBulmaAsync()
    {
        await CreatureCmd.Heal(Owner.Creature, GohanBalance.TimeMachineEventHeal);
        SetEventFinished(PageDescription("HELP_BULMA"));
    }
}
