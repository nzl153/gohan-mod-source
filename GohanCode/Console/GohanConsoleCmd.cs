using GohanMod.GohanCode.Future;
using GohanMod.GohanCode.Growth;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.DevConsole;
using MegaCrit.Sts2.Core.DevConsole.ConsoleCommands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Runs;

namespace GohanMod.GohanCode.Console;

/// <summary>
/// 悟饭测试控制台命令：
/// - <c>gohan info</c>：查看当前年龄、路线、学识、锻炼与成长进度；
/// - <c>gohan age namek|cell|adult</c>：设置年龄段（成年时按当前学识/锻炼重算路线）；
/// - <c>gohan knowledge &lt;n&gt;</c>：设置基础学识并重算路线；
/// - <c>gohan training &lt;n&gt;</c>：设置锻炼并重算路线；
/// - <c>gohan future [base|ss|lasthope]</c>：战斗中直接进入未来悟饭指定阶段。
/// </summary>
public sealed class GohanConsoleCmd : AbstractConsoleCmd
{
    private static readonly string[] Subcommands = ["age", "knowledge", "training", "future", "info"];
    private static readonly string[] AgeArgs = ["namek", "cell", "adult"];
    private static readonly string[] FutureStageArgs = ["base", "ss", "lasthope"];

    public override string CmdName => "gohan";
    public override string Args => "<age|knowledge|training|future|info> [value]";
    public override string Description => "Inspect or set Gohan's age, knowledge, training, or enter Future Gohan stages in combat.";
    public override bool IsNetworked => true;

    public override CmdResult Process(Player issuingPlayer, string[] args)
    {
        if (issuingPlayer == null || !RunManager.Instance.IsInProgress)
        {
            return new CmdResult(success: false, "A run does not appear to be in progress.");
        }

        if (!GohanGrowth.IsGohan(issuingPlayer))
        {
            return new CmdResult(success: false, "Current player is not Gohan.");
        }

        if (args.Length == 0)
        {
            return new CmdResult(success: true, FormatSummary(issuingPlayer));
        }

        var sub = args[0].ToLowerInvariant();
        switch (sub)
        {
            case "info":
                return new CmdResult(success: true, FormatSummary(issuingPlayer));

            case "age":
                if (args.Length < 2 || !TryParseAge(args[1], out var age))
                {
                    return new CmdResult(success: false, "Usage: gohan age namek|cell|adult");
                }

                GohanGrowth.DebugSetAge(issuingPlayer, age);
                return new CmdResult(success: true, $"Age set to {age}. {FormatSummary(issuingPlayer)}");

            case "knowledge":
            case "study":
                if (args.Length < 2 || !int.TryParse(args[1], out var knowledge) || knowledge < 0)
                {
                    return new CmdResult(success: false, "Usage: gohan knowledge <non-negative int>");
                }

                GohanGrowth.DebugSetStudy(issuingPlayer, knowledge);
                return new CmdResult(success: true, $"Knowledge set to {knowledge}. {FormatSummary(issuingPlayer)}");

            case "training":
            case "train":
                if (args.Length < 2 || !int.TryParse(args[1], out var training) || training < 0)
                {
                    return new CmdResult(success: false, "Usage: gohan training <non-negative int>");
                }

                GohanGrowth.DebugSetTrain(issuingPlayer, training);
                return new CmdResult(success: true, $"Training set to {training}. {FormatSummary(issuingPlayer)}");

            case "future":
                if (!CombatManager.Instance.IsInProgress)
                {
                    return new CmdResult(success: false, "Future Gohan stages can only be entered during combat.");
                }

                var stageArg = args.Length >= 2 ? args[1] : "base";
                if (!TryParseFutureStage(stageArg, out var targetStage))
                {
                    return new CmdResult(success: false, "Usage: gohan future [base|ss|lasthope]");
                }

                var task = GohanFuture.DebugEnterStageAsync(issuingPlayer, targetStage);
                return new CmdResult(task, success: true, $"Entering Future Gohan stage: {targetStage}.");

            default:
                return new CmdResult(success: false, $"Unknown subcommand '{args[0]}'. Usage: gohan {Args}");
        }
    }

    public override CompletionResult GetArgumentCompletions(Player player, string[] args)
    {
        if (args.Length <= 1)
        {
            return CompleteArgument(Subcommands, Array.Empty<string>(), args.FirstOrDefault() ?? string.Empty, CompletionType.Subcommand);
        }

        if (args.Length == 2 && args[0].Equals("age", StringComparison.OrdinalIgnoreCase))
        {
            return CompleteArgument(AgeArgs, [args[0]], args[1]);
        }

        if (args.Length == 2 && args[0].Equals("future", StringComparison.OrdinalIgnoreCase))
        {
            return CompleteArgument(FutureStageArgs, [args[0]], args[1]);
        }

        return base.GetArgumentCompletions(player, args);
    }

    private static bool TryParseAge(string raw, out GohanAge age)
    {
        switch (raw.ToLowerInvariant())
        {
            case "namek":
                age = GohanAge.Namek;
                return true;
            case "cell":
                age = GohanAge.Cell;
                return true;
            case "adult":
                age = GohanAge.Adult;
                return true;
            default:
                age = GohanAge.Namek;
                return false;
        }
    }

    private static bool TryParseFutureStage(string raw, out GohanFutureStage stage)
    {
        switch (raw.ToLowerInvariant())
        {
            case "base":
            case "1":
                stage = GohanFutureStage.Base;
                return true;
            case "ss":
            case "ss1":
            case "supersaiyan":
            case "2":
                stage = GohanFutureStage.SuperSaiyan;
                return true;
            case "lasthope":
            case "hope":
            case "3":
                stage = GohanFutureStage.LastHope;
                return true;
            default:
                stage = GohanFutureStage.None;
                return false;
        }
    }

    private static string FormatSummary(Player player)
    {
        var age = GohanGrowth.GetAge(player);
        var route = GohanGrowth.GetRoute(player);
        var baseStudy = GohanGrowth.GetBaseStudy(player);
        var effectiveStudy = GohanGrowth.GetStudy(player);
        var train = GohanGrowth.GetTrain(player);
        var progress = GohanGrowth.GetGrowthProgress(player);
        var studyText = effectiveStudy == baseStudy ? $"{baseStudy}" : $"{baseStudy} (effective {effectiveStudy})";
        var summary = $"Gohan => Age={age}, Route={route}, Knowledge={studyText}, Training={train}, Diff={baseStudy - train}, Progress={progress}/{GohanBalance.GrowthProgressPerStage}";
        var futureStage = GohanFuture.GetStage(player.Creature);
        if (futureStage != GohanFutureStage.None)
        {
            summary += $", FutureStage={futureStage}, Resolve={ResolvePower.Get(player.Creature)}";
        }

        return summary;
    }
}
