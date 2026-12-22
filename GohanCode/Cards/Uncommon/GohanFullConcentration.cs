using BaseLib.Utils;
using GohanMod.GohanCode.Future;
using GohanMod.GohanCode.Potential;
using GohanMod.GohanCode.Powers;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace GohanMod.GohanCode.Cards.Uncommon;

public class GohanFullConcentration()
    : GohanDualCard(GohanBalance.FullConcentrationCost, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    private const string TimidDrawKey = "TimidDraw";
    private const string AwakenedDrawKey = "AwakenedDraw";

    protected override string ArtName => "gohan_full_concentration";
    public override bool GainsBlock => true;

    protected override bool ShouldGlowGoldInternal =>
        CombatState != null
        && IsMutable
        && Owner != null
        && (ResolveActiveStance(Owner.Creature) == GohanStance.Timid
            || (!GohanFuture.IsActive(Owner.Creature) && Owner.Creature.HasPower<DoubleLifePower>()))
        && HasAttackingEnemy();

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new BlockVar(GohanBalance.FullConcentrationTimidBlock, ValueProp.Move),
        new CardsVar(TimidDrawKey, GohanBalance.FullConcentrationTimidDraw),
        new EnergyVar(GohanBalance.FullConcentrationEnergy),
        new CardsVar(AwakenedDrawKey, GohanBalance.FullConcentrationUpgradeDraw),
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        EnergyHoverTip,
        HoverTipFactory.FromKeyword(CardKeyword.Exhaust),
    ];

    protected override async Task OnPlayTimid(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (HasAttackingEnemy())
        {
            await CommonActions.CardBlock(this, cardPlay);
            return;
        }

        await CardPileCmd.Draw(choiceContext, DynamicVars[TimidDrawKey].BaseValue, Owner);
    }

    protected override async Task OnPlayAwakened(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var chosen = (await CardSelectCmd.FromHand(
            choiceContext,
            Owner,
            new CardSelectorPrefs(CardSelectorPrefs.ExhaustSelectionPrompt, GohanBalance.FullConcentrationAwakenedExhaustCount),
            null,
            this)).FirstOrDefault();

        if (chosen != null)
        {
            await CardCmd.Exhaust(choiceContext, chosen);
        }

        if (!Owner.Creature.IsAlive || !CombatManager.Instance.IsInProgress)
        {
            return;
        }

        await PlayerCmd.GainEnergy(DynamicVars.Energy.BaseValue, Owner);
        if (IsUpgraded && Owner.Creature.IsAlive && CombatManager.Instance.IsInProgress)
        {
            await CardPileCmd.Draw(choiceContext, DynamicVars[AwakenedDrawKey].BaseValue, Owner);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(GohanBalance.FullConcentrationTimidBlockUpgrade);
        DynamicVars[TimidDrawKey].UpgradeValueBy(GohanBalance.FullConcentrationTimidDrawUpgrade);
    }

    private bool HasAttackingEnemy() =>
        CombatState != null && CombatState.HittableEnemies.Any(static e => e.Monster?.IntendsToAttack ?? false);
}
