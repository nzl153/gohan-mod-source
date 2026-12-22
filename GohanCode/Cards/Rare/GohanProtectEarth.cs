using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace GohanMod.GohanCode.Cards.Rare;

public class GohanProtectEarth()
    : GohanCard(GohanBalance.ProtectEarthCost, CardType.Skill, CardRarity.Rare, TargetType.AllAllies)
{
    protected override string ArtName => "gohan_protect_earth";
    public override CardMultiplayerConstraint MultiplayerConstraint => CardMultiplayerConstraint.MultiplayerOnly;
    public override bool GainsBlock => true;

    public override IEnumerable<CardKeyword> CanonicalKeywords =>
    [
        CardKeyword.Exhaust,
    ];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new BlockVar(GohanBalance.ProtectEarthBlock, ValueProp.Move),
    ];

    protected override async Task OnPlayCard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (CombatState == null)
        {
            return;
        }

        // 照原版 Rally：GetTeammatesOf 包含己方全体玩家，逐个按牌面格挡结算。
        var allies = CombatState.GetTeammatesOf(Owner.Creature)
            .Where(static c => c is { IsAlive: true, IsPlayer: true })
            .ToList();

        foreach (var ally in allies)
        {
            if (ally.IsAlive && CombatManager.Instance.IsInProgress)
            {
                await CreatureCmd.GainBlock(ally, DynamicVars.Block, cardPlay);
            }
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(GohanBalance.ProtectEarthUpgradeBlockBonus);
    }
}
