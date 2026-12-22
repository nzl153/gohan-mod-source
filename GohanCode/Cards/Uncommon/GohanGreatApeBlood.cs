using GohanMod.GohanCode.Growth;
using GohanMod.GohanCode.Potential;
using GohanMod.GohanCode.Powers;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;

namespace GohanMod.GohanCode.Cards.Uncommon;

public class GohanGreatApeBlood()
    : GohanCard(GohanBalance.GreatApeBloodCost, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    private const string NamekPotentialKey = "NamekPotential";
    private const string LaterPotentialKey = "LaterPotential";

    protected override string ArtName => "gohan_great_ape_blood";

    private bool IsCellOrLater => IsMutable && Owner != null && GohanGrowth.GetAge(Owner) >= GohanAge.Cell;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new PowerVar<PotentialPower>(NamekPotentialKey, GohanBalance.GreatApeBloodNamekPotential),
        new PowerVar<PotentialPower>(LaterPotentialKey, GohanBalance.GreatApeBloodLaterPotential),
        new PowerVar<StrengthPower>(GohanBalance.GreatApeBloodLaterTempStrength),
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        HoverTipFactory.FromPower<PotentialPower>(),
        HoverTipFactory.FromPower<StrengthPower>(),
    ];

    protected override void AddExtraArgsToDescription(LocString description)
    {
        description.Add("IsCellOrLater", IsCellOrLater ? 1 : 0);
    }

    protected override async Task OnPlayCard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (!IsCellOrLater)
        {
            await PotentialPower.AddAsync(choiceContext, Owner.Creature, DynamicVars[NamekPotentialKey].IntValue, this);
            return;
        }

        await PotentialPower.AddAsync(choiceContext, Owner.Creature, DynamicVars[LaterPotentialKey].IntValue, this);
        if (!Owner.Creature.IsAlive || !CombatManager.Instance.IsInProgress)
        {
            return;
        }

        await PowerCmd.Apply<GohanTemporaryStrengthPower>(
            choiceContext,
            Owner.Creature,
            DynamicVars.Strength.BaseValue,
            Owner.Creature,
            this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars[NamekPotentialKey].UpgradeValueBy(GohanBalance.GreatApeBloodUpgradePotentialBonus);
        DynamicVars[LaterPotentialKey].UpgradeValueBy(GohanBalance.GreatApeBloodUpgradePotentialBonus);
        DynamicVars.Strength.UpgradeValueBy(GohanBalance.GreatApeBloodUpgradeStrengthBonus);
    }
}
