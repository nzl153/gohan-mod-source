using GohanMod.GohanCode.Potential;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace GohanMod.GohanCode.Cards.Rare;

public class GohanZFightersAssemble()
    : GohanCard(GohanBalance.ZFightersAssembleCost, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    private const string PotentialKey = "Potential";

    protected override string ArtName => "gohan_z_fighters_assemble";
    public override CardMultiplayerConstraint MultiplayerConstraint => CardMultiplayerConstraint.MultiplayerOnly;
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CardsVar(GohanBalance.ZFightersAssembleDraw),
        new EnergyVar(GohanBalance.ZFightersAssembleEnergy),
        new DynamicVar(PotentialKey, GohanBalance.ZFightersAssemblePotentialPerAlly),
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        EnergyHoverTip,
        HoverTipFactory.FromPower<PotentialPower>(),
    ];

    protected override async Task OnPlayCard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (CombatState == null)
        {
            return;
        }

        var players = CombatState.GetTeammatesOf(Owner.Creature)
            .Where(static c => c is { IsAlive: true, IsPlayer: true })
            .ToList();

        foreach (var creature in players)
        {
            if (!creature.IsAlive || !CombatManager.Instance.IsInProgress)
            {
                continue;
            }

            await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, creature.Player);
            await PlayerCmd.GainEnergy(DynamicVars.Energy.BaseValue, creature.Player);
        }

        var allies = players.Count(c => c != Owner.Creature && c.IsAlive);
        await PotentialPower.AddAsync(choiceContext, Owner.Creature, allies * DynamicVars[PotentialKey].IntValue, this);
    }

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(GohanBalance.ZFightersAssembleUpgradeCost - GohanBalance.ZFightersAssembleCost);
    }
}
