using GohanMod.GohanCode.Potential;
using GohanMod.GohanCode.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace GohanMod.GohanCode.Cards.Rare;

public class GohanCellGames()
    : GohanCard(GohanBalance.CellGamesCost, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    private const string PotentialKey = "Potential";

    protected override string ArtName => "gohan_cell_games";

    public override IEnumerable<CardKeyword> CanonicalKeywords =>
    [
        CardKeyword.Exhaust,
    ];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new PowerVar<PotentialPower>(PotentialKey, GohanBalance.CellGamesPotentialGain),
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        HoverTipFactory.FromPower<PotentialPower>(),
    ];

    protected override async Task OnPlayCard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PotentialPower.AddAsync(choiceContext, Owner.Creature, DynamicVars[PotentialKey].IntValue, this);
        await PowerCmd.Apply<CellGamesPower>(choiceContext, Owner.Creature, 1m, Owner.Creature, this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars[PotentialKey].UpgradeValueBy(GohanBalance.CellGamesUpgradePotentialBonus);
    }
}
