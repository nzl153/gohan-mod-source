using Godot;
using GohanMod.GohanCode.Potential;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace GohanMod.GohanCode.Relics;

/// <summary>
/// 四星球（奥罗巴斯升级版「四星球帽子」）：
/// 继承 <see cref="FourStarHat"/> 以保留成长状态悬浮框。
/// </summary>
public sealed class FourStarBall : FourStarHat
{
    private const string PotentialKey = "Potential";
    private const string TurnPotentialKey = "TurnPotential";

    protected override string ArtName =>
        ResourceLoader.Exists(GohanAssets.RelicIcon("z_sword")) ? "z_sword" : "four_star_hat";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar(PotentialKey, GohanBalance.FourStarBallStartingPotential),
        new DynamicVar(TurnPotentialKey, GohanBalance.FourStarBallPotentialPerTurn),
    ];

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player != Owner
            || !Owner.Creature.IsAlive
            || !CombatManager.Instance.IsInProgress
            || Owner.Creature.CombatState?.RoundNumber <= 1)
        {
            return;
        }

        Flash();
        await PotentialPower.AddAsync(
            choiceContext,
            Owner.Creature,
            DynamicVars[TurnPotentialKey].IntValue,
            null);
    }
}
