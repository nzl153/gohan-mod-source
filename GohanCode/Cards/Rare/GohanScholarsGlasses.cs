using GohanMod.GohanCode.Growth;
using GohanMod.GohanCode.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace GohanMod.GohanCode.Cards.Rare;

public class GohanScholarsGlasses()
    : GohanCard(GohanBalance.ScholarsGlassesCost, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    private const string StudyThresholdKey = "StudyThreshold";

    protected override string ArtName => "gohan_scholars_glasses";

    protected override bool ShouldGlowGoldInternal =>
        GohanGrowth.GetStudy(Owner) >= DynamicVars[StudyThresholdKey].IntValue;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CardsVar(GohanBalance.ScholarsGlassesDrawPerTurn),
        new DynamicVar(StudyThresholdKey, GohanBalance.ScholarsGlassesStudyThreshold),
        new EnergyVar(GohanBalance.ScholarsGlassesEnergyBonus),
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        EnergyHoverTip,
    ];

    protected override async Task OnPlayCard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<ScholarsGlassesPower>(choiceContext, Owner.Creature, 1m, Owner.Creature, this);
    }

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(GohanBalance.ScholarsGlassesUpgradeCost - GohanBalance.ScholarsGlassesCost);
    }
}
