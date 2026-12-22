using GohanMod.GohanCode.Cards.Status;
using GohanMod.GohanCode.Cards.Token;
using GohanMod.GohanCode.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace GohanMod.GohanCode.Cards.Uncommon;

public class GohanFearToFury()
    : GohanCard(GohanBalance.FearToFuryCost, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    private const string TransformCountKey = "TransformCount";

    protected override string ArtName => "gohan_fear_to_fury";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new PowerVar<FearToFuryPower>(TransformCountKey, GohanBalance.FearToFuryTransformPerTurn),
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        HoverTipFactory.FromCard<GohanFear>(),
        HoverTipFactory.FromCard<GohanCourage>(),
    ];

    protected override async Task OnPlayCard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<FearToFuryPower>(
            choiceContext,
            Owner.Creature,
            DynamicVars[TransformCountKey].BaseValue,
            Owner.Creature,
            this);
    }

    protected override void OnUpgrade()
    {
        AddKeyword(CardKeyword.Innate);
    }
}
