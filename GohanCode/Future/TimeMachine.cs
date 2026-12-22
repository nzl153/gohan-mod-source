using Godot;
using GohanMod.GohanCode.Relics;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves.Runs;

namespace GohanMod.GohanCode.Future;

/// <summary>
/// 遗物「时光机」（商店稀有度，不进商店与随机遗物池，仅从事件「时光机」获得）：
/// 每场战斗可激活一次，变为未来悟饭直到战斗结束。
/// </summary>
public sealed class TimeMachine : GohanRelic
{
    protected override string ArtName =>
        ResourceLoader.Exists(GohanAssets.RelicIcon("time_machine")) ? "time_machine" : "four_star_hat";

    public override RelicRarity Rarity => RelicRarity.Shop;

    // 仅从「时光机」事件获得，不进商店与随机抓取袋。
    public override bool IsAllowedInShops => false;

#if STS2_V113
    protected override bool IsAllowedInternal(IRunState runState) => false;
#else
    public override bool IsAllowed(IRunState runState) => false;
#endif

    // 由联机同步动作写入，确保两端一致且战斗存档可还原。
    [SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
    private bool _futureUsedThisCombat { get; set; }

    public bool UsedThisCombat => _futureUsedThisCombat;

    // 仅本地防连点，动作执行或被主机取消时复位。
    public bool RequestPending { get; set; }

    public override Task BeforeCombatStart()
    {
        _futureUsedThisCombat = false;
        RequestPending = false;
        return Task.CompletedTask;
    }

    public override Task AfterCombatEnd(CombatRoom room)
    {
        _futureUsedThisCombat = false;
        RequestPending = false;
        return Task.CompletedTask;
    }

    public void MarkUsed()
    {
        _futureUsedThisCombat = true;
        RequestPending = false;
        Flash();
    }
}
