using GohanMod.GohanCode.Potential;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace GohanMod.GohanCode.Cards.Common;

public class GohanBattered() : GohanCard(GohanBalance.BatteredCost, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    private const string PotentialKey = "Potential";

    protected override string ArtName => "gohan_battered";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new HpLossVar(GohanBalance.BatteredHpLoss),
        new PowerVar<PotentialPower>(PotentialKey, GohanBalance.BatteredPotentialGain),
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        HoverTipFactory.FromPower<PotentialPower>(),
    ];

    protected override async Task OnPlayCard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.Damage(
            choiceContext,
            Owner.Creature,
            DynamicVars.HpLoss.BaseValue,
            ValueProp.Unblockable | ValueProp.Unpowered | ValueProp.Move,
            this,
            cardPlay);

        if (!Owner.Creature.IsAlive || !CombatManager.Instance.IsInProgress)
        {
            return;
        }

        await PotentialPower.AddAsync(choiceContext, Owner.Creature, DynamicVars[PotentialKey].IntValue, this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.HpLoss.UpgradeValueBy(GohanBalance.BatteredUpgradeHpLossDelta);
    }
}
