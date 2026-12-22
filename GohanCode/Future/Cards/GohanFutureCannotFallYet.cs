using GohanMod.GohanCode.Potential;
using GohanMod.GohanCode.Cards;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace GohanMod.GohanCode.Future.Cards;

public class GohanFutureCannotFallYet()
    : GohanCard(GohanBalance.FutureCannotFallYetCost, CardType.Power, CardRarity.Token, TargetType.Self)
{
    private const string SurviveHpKey = "SurviveHp";

    protected override string ArtName => "gohan_future_cannot_fall_yet";
    protected override string PlaceholderArtName => "gohan_unyielding";

    public override bool CanBeGeneratedInCombat => false;
    public override bool CanBeGeneratedByModifiers => false;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar(SurviveHpKey, GohanBalance.FutureCannotFallYetSurviveHp),
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        HoverTipFactory.FromPower<CannotFallYetPower>(),
        HoverTipFactory.FromPower<ResolvePower>(),
        HoverTipFactory.Static(StaticHoverTip.Block),
    ];

    protected override async Task OnPlayCard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (Owner.Creature.HasPower<CannotFallYetPower>()
            || PotentialTrackerPower.HasUsedCannotFallYet(Owner.Creature))
        {
            return;
        }

        await PowerCmd.Apply<CannotFallYetPower>(choiceContext, Owner.Creature, 1m, Owner.Creature, this);
    }

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(GohanBalance.FutureCannotFallYetUpgradeCost - GohanBalance.FutureCannotFallYetCost);
    }
}
