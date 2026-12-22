using GohanMod.GohanCode.Potential;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace GohanMod.GohanCode.Powers;

/// <summary>
/// 供需要响应「懦弱 ↔ 觉醒」状态切换的能力（如「伟大的赛亚人」「下定决心」）实现。
/// 由 <see cref="PotentialTrackerPower"/> 在潜力跨越觉醒门槛时集中派发，无静态事件、联机确定。
/// </summary>
public interface IStanceChangeListener
{
    Task OnStanceChangedAsync(PlayerChoiceContext choiceContext, GohanStance oldStance, GohanStance newStance);
}
