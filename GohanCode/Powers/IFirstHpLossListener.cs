using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace GohanMod.GohanCode.Powers;

/// <summary>
/// 供需要响应「每回合首次掉血」的能力（如「比克的教导」「荒野求生」）实现。
/// 复用 <see cref="Potential.PotentialTrackerPower"/> 的每回合首次掉血判定，避免各能力重复记账。
/// </summary>
public interface IFirstHpLossListener
{
    Task OnFirstHpLossThisRoundAsync(PlayerChoiceContext choiceContext, DamageResult result);
}
