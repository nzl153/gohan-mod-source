using GohanMod.GohanCode.Potential;
using GohanMod.GohanCode.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace GohanMod.GohanCode.Cards.Rare;

public class GohanEnragedPotential()
    : GohanCard(GohanBalance.EnragedPotentialCost, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    private const string PotentialKey = "Potential";

    protected override string ArtName => "gohan_enraged_potential";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new PowerVar<EnragedPotentialPower>(PotentialKey, GohanBalance.EnragedPotentialPerHpLoss),
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        HoverTipFactory.FromPower<PotentialPower>(),
    ];

    protected override async Task OnPlayCard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<EnragedPotentialPower>(
            choiceContext,
            Owner.Creature,
            DynamicVars[PotentialKey].BaseValue,
            Owner.Creature,
            this);
    }

    protected override void OnUpgrade()
    {
        AddKeyword(CardKeyword.Innate);
    }
}
