using GohanMod.GohanCode.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace GohanMod.GohanCode.Cards.Uncommon;

public class GohanNimbusCloud()
    : GohanCard(GohanBalance.NimbusCloudCost, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    private const string NimbusPowerKey = nameof(GohanNimbusCloudPower);

    protected override string ArtName => "gohan_nimbus_cloud";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new PowerVar<GohanNimbusCloudPower>(GohanBalance.NimbusCloudBlock),
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        HoverTipFactory.FromPower<GohanNimbusCloudPower>(),
    ];

    protected override async Task OnPlayCard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<GohanNimbusCloudPower>(
            choiceContext,
            Owner.Creature,
            DynamicVars[NimbusPowerKey].BaseValue,
            Owner.Creature,
            this);
    }

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(GohanBalance.NimbusCloudUpgradeCost - GohanBalance.NimbusCloudCost);
    }
}
