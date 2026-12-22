using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace GohanMod.GohanCode.Cards.Uncommon;

public class GohanClassNotes()
    : GohanCard(GohanBalance.ClassNotesCost, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override string ArtName => "gohan_class_notes";

    protected override async Task OnPlayCard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var picked = await CardSelectCmd.FromCombatPile(
            choiceContext,
            PileType.Draw.GetPile(Owner),
            Owner,
            new CardSelectorPrefs(SelectionScreenPrompt, GohanBalance.ClassNotesPick),
            static c => c is GohanCard { CardKind: GohanCardKind.Dual });
        foreach (var card in picked.ToList())
        {
            await CardPileCmd.Add(card, PileType.Hand);
        }
    }

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(GohanBalance.ClassNotesUpgradeCost - GohanBalance.ClassNotesCost);
    }
}
