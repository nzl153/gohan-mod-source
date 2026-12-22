using GohanMod.GohanCode.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace GohanMod.GohanCode.Cards.Rare;

public class GohanNotebook()
    : GohanCard(GohanBalance.NotebookCost, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    private const string ExtraPlaysKey = "ExtraPlays";

    protected override string ArtName => "gohan_notebook";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new PowerVar<GohanNotebookPower>(ExtraPlaysKey, GohanBalance.NotebookExtraPlaysPerTurn),
    ];

    protected override async Task OnPlayCard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<GohanNotebookPower>(
            choiceContext,
            Owner.Creature,
            DynamicVars[ExtraPlaysKey].BaseValue,
            Owner.Creature,
            this);
    }

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(GohanBalance.NotebookUpgradeCost - GohanBalance.NotebookCost);
    }
}
