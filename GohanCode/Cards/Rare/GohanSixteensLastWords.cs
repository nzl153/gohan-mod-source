using GohanMod.GohanCode.Growth;
using GohanMod.GohanCode.Potential;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace GohanMod.GohanCode.Cards.Rare;

public class GohanSixteensLastWords()
    : GohanCard(GohanBalance.SixteensLastWordsCost, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    private const string CellPotentialKey = "CellPotential";
    private const string OtherPotentialKey = "OtherPotential";

    protected override string ArtName => "gohan_sixteens_last_words";

    private bool IsCellSaga => IsMutable && Owner != null && GohanGrowth.GetAge(Owner) == GohanAge.Cell;

    public override IEnumerable<CardKeyword> CanonicalKeywords =>
    [
        CardKeyword.Exhaust,
        CardKeyword.Ethereal,
    ];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new PowerVar<PotentialPower>(CellPotentialKey, GohanBalance.SixteensLastWordsCellPotential),
        new PowerVar<PotentialPower>(OtherPotentialKey, GohanBalance.SixteensLastWordsOtherPotential),
    ];

    protected override bool IsPlayable =>
        base.IsPlayable && (!IsMutable || CombatState == null || PotentialTrackerPower.HasLostHpThisRound(Owner?.Creature));

    protected override bool ShouldGlowGoldInternal => PotentialTrackerPower.HasLostHpThisRound(Owner?.Creature);

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        HoverTipFactory.FromPower<PotentialPower>(),
    ];

    protected override void AddExtraArgsToDescription(LocString description)
    {
        description.Add("IsCellSaga", IsCellSaga ? 1 : 0);
    }

    protected override async Task OnPlayCard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var gain = IsCellSaga
            ? DynamicVars[CellPotentialKey].IntValue
            : DynamicVars[OtherPotentialKey].IntValue;
        await PotentialPower.AddAsync(choiceContext, Owner.Creature, gain, this);
    }

    protected override void OnUpgrade()
    {
        RemoveKeyword(CardKeyword.Ethereal);
    }
}
