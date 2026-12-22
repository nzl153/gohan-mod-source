using GohanMod.GohanCode.Potential;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace GohanMod.GohanCode.Cards.Uncommon;

public class GohanLeaveMyDadAlone()
    : GohanCard(GohanBalance.LeaveMyDadAloneCost, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    private const string PotentialKey = "Potential";

    protected override string ArtName => "gohan_leave_my_dad_alone";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(GohanBalance.LeaveMyDadAloneDamage, ValueProp.Move),
        new HpLossVar(GohanBalance.LeaveMyDadAloneHpLoss),
        new PowerVar<PotentialPower>(PotentialKey, GohanBalance.LeaveMyDadAlonePotentialGain),
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        HoverTipFactory.FromPower<PotentialPower>(),
    ];

    protected override async Task OnPlayCard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Target != null)
        {
            await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
                .FromCard(this, cardPlay)
                .Targeting(cardPlay.Target)
                .WithHitFx("vfx/vfx_attack_blunt")
                .Execute(choiceContext);
        }

        if (!Owner.Creature.IsAlive || CombatManager.Instance.IsOverOrEnding)
        {
            return;
        }

        await CreatureCmd.Damage(
            choiceContext,
            Owner.Creature,
            DynamicVars.HpLoss.BaseValue,
            ValueProp.Unblockable | ValueProp.Unpowered | ValueProp.Move,
            this,
            cardPlay);

        if (!Owner.Creature.IsAlive || CombatManager.Instance.IsOverOrEnding)
        {
            return;
        }

        await PotentialPower.AddAsync(choiceContext, Owner.Creature, DynamicVars[PotentialKey].IntValue, this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(GohanBalance.LeaveMyDadAloneUpgradeDamageBonus);
    }
}
