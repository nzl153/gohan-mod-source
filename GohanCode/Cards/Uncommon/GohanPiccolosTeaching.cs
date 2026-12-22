using MegaCrit.Sts2.Core.ValueProps;
using GohanMod.GohanCode.Potential;
using GohanMod.GohanCode.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace GohanMod.GohanCode.Cards.Uncommon;

public class GohanPiccolosTeaching()
    : GohanCard(GohanBalance.PiccolosTeachingCost, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    private const string PotentialKey = "Potential";

    protected override string ArtName => "gohan_piccolos_teaching";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new PowerVar<PiccolosTeachingPower>(PotentialKey, GohanBalance.PiccolosTeachingBonusPotential),
        new DynamicVar("Threshold", GohanBalance.AwakenThreshold),
        new BlockVar(GohanBalance.PiccolosTeachingBlock, ValueProp.Unpowered),
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        HoverTipFactory.FromPower<PotentialPower>(),
    ];

    protected override async Task OnPlayCard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<PiccolosTeachingPower>(
            choiceContext,
            Owner.Creature,
            DynamicVars[PotentialKey].BaseValue,
            Owner.Creature,
            this);
    }

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(GohanBalance.PiccolosTeachingUpgradeCost - GohanBalance.PiccolosTeachingCost);
    }
}
