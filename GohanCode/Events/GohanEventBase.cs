using BaseLib.Abstracts;
using Godot;
using GohanMod.GohanCode.Config;
using GohanMod.GohanCode.Growth;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.ValueProps;

namespace GohanMod.GohanCode.Events;

/// <summary>
/// 悟饭特色事件：队里有悟饭才进池。所有人看到同一组选项（数量、顺序都一样，联机不分叉），
/// 碰悟饭机制的选项对其他角色锁住，通用选项人人可选。
/// </summary>
public abstract class GohanEventBase : CustomEventModel
{
    protected abstract string ArtName { get; }

    public override string CustomInitialPortraitPath =>
        ResourceLoader.Exists(GohanAssets.EventPortrait(ArtName))
            ? GohanAssets.EventPortrait(ArtName)
            : GohanAssets.TimeMachineEventPortrait;

    public override bool IsAllowed(IRunState runState) =>
        !(GohanModConfig.DisableModEvents && RunManager.Instance.IsSingleplayerOrFakeMultiplayer)
        && runState.Players.Any(GohanGrowth.IsGohan);

    protected bool OwnerIsGohan => GohanGrowth.IsGohan(Owner);

    protected EventOption GohanOnly(System.Func<Task> action, string key) =>
        new(this, OwnerIsGohan ? action : null, OptionKey(key));

    protected EventOption Anyone(System.Func<Task> action, string key) => new(this, action, OptionKey(key));

    protected string OptionKey(string key) => $"{Id.Entry}.pages.INITIAL.options.{key}";

    protected Task LoseHp(int amount) =>
        CreatureCmd.Damage(new ThrowingPlayerChoiceContext(), Owner.Creature, amount, ValueProp.Unblockable | ValueProp.Unpowered, null, null);

    protected Task LoseMaxHp(int amount) =>
#if STS2_V113
        CreatureCmd.LoseMaxHp(new ThrowingPlayerChoiceContext(), Owner.Creature, amount, cardSource: null);
#else
        CreatureCmd.LoseMaxHp(new ThrowingPlayerChoiceContext(), Owner.Creature, amount, isFromCard: false);
#endif

    protected Task Finish(string page)
    {
        SetEventFinished(PageDescription(page));
        return Task.CompletedTask;
    }
}
