using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace GohanMod.GohanCode.Future;

/// <summary>
/// 未来悟饭专属可见计数「决意」：
/// 每次失去生命 +1（由阶段能力监听，0 层时挨打也能触发），同时接住所有原本获得/扣除潜力的效果。
/// </summary>
public sealed class ResolvePower : CustomPowerModel
{
    private const string AwakeningThresholdKey = "AwakeningThreshold";
    private const string LastHopeThresholdKey = "LastHopeThreshold";

    public override PowerInstanceType InstanceType => PowerInstanceType.None;
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override string CustomPackedIconPath =>
        GohanAssets.PowerIconOrFallback("potential", GohanAssets.PowerIcon("unyielding"));

    public override string CustomBigIconPath =>
        GohanAssets.PowerBigIconOrFallback("potential", GohanAssets.PowerBigIcon("unyielding"));

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar(AwakeningThresholdKey, GohanBalance.FutureSuperSaiyanResolveThreshold),
        new DynamicVar(LastHopeThresholdKey, GohanBalance.FutureLastHopeResolveThreshold),
    ];

    public static int Get(Creature creature) => creature?.GetPowerAmount<ResolvePower>() ?? 0;

    public static async Task AddAsync(
        PlayerChoiceContext choiceContext,
        Creature target,
        int amount,
        CardModel cardSource)
    {
        if (amount <= 0 || !CombatManager.Instance.IsInProgress || !target.IsAlive)
        {
            return;
        }

        await PowerCmd.Apply<ResolvePower>(choiceContext, target, amount, target, cardSource);
    }
}
