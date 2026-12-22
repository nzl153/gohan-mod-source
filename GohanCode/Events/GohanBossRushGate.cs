#nullable enable
using BaseLib.Abstracts;
using Godot;
using GohanMod.GohanCode.Acts;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Events;
using MegaCrit.Sts2.Core.Runs;

namespace GohanMod.GohanCode.Events;

public sealed class GohanBossRushGate : CustomEventModel
{
    public override string CustomInitialPortraitPath => GohanAssets.EventPortrait("gohan_boss_rush_gate");
    public override bool IsShared => true;
    public override bool IsAllowed(IRunState runState) => false;

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
    [
        new(this, () => Choose(enterBossRush: true), $"{Id.Entry}.pages.INITIAL.options.ENTER"),
        new(this, () => Choose(enterBossRush: false), $"{Id.Entry}.pages.INITIAL.options.FINISH"),
    ];

    private async Task Choose(bool enterBossRush)
    {
        if (enterBossRush && Owner?.Creature is { IsAlive: true } creature)
        {
            await CreatureCmd.Heal(creature, Math.Ceiling(creature.MaxHp * GohanBalance.BossRushEnterHealPercent / 100m));
        }

        bool isLocal = LocalContext.IsMe(Owner);
        // 空选项同样会把事件标成结束，「继续」按钮由 GohanBossRushGateProceedPatch 拦掉。
        SetEventState(InitialDescription, []);
        if (isLocal)
        {
            // EventRoom.Exit 会等待选项任务结束，先返回再切房。
            Callable.From(() =>
            {
                TaskHelper.RunSafely(ContinueRun(enterBossRush));
            }).CallDeferred();
        }
    }

    private static Task ContinueRun(bool enterBossRush)
    {
        var run = RunManager.Instance;
        if (enterBossRush)
        {
            return run.EnterAct(GohanActFour.ActIndex);
        }

        run.WinTime = run.RunTime;
        return GohanBossRushGatePatch.EnterEvent(run, ModelDb.Event<TheArchitect>());
    }
}
