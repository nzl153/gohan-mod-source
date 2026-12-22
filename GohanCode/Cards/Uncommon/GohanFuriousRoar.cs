using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;

namespace GohanMod.GohanCode.Cards.Uncommon;

public class GohanFuriousRoar()
    : GohanDualCard(GohanBalance.FuriousRoarCost, CardType.Skill, CardRarity.Uncommon, TargetType.AllEnemies)
{
    private const string StrengthLossKey = "StrengthLoss";

    protected override string ArtName => "gohan_furious_roar";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar(StrengthLossKey, GohanBalance.FuriousRoarTimidStrengthLoss),
        new PowerVar<VulnerablePower>(GohanBalance.FuriousRoarAwakenedVulnerable),
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        HoverTipFactory.FromPower<StrengthPower>(),
        HoverTipFactory.FromPower<VulnerablePower>(),
    ];

    protected override async Task OnPlayTimid(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var enemies = CombatState?.HittableEnemies.Where(static e => e.IsAlive).ToList();
        if (enemies is { Count: > 0 })
        {
            await PowerCmd.Apply<PiercingWailPower>(
                choiceContext,
                enemies,
                DynamicVars[StrengthLossKey].BaseValue,
                Owner.Creature,
                this);
        }
    }

    protected override async Task OnPlayAwakened(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var enemies = CombatState?.HittableEnemies.Where(static e => e.IsAlive).ToList();
        if (enemies is { Count: > 0 })
        {
            await PowerCmd.Apply<VulnerablePower>(
                choiceContext,
                enemies,
                DynamicVars["VulnerablePower"].BaseValue,
                Owner.Creature,
                this);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars[StrengthLossKey].UpgradeValueBy(GohanBalance.FuriousRoarTimidStrengthLossUpgrade);
        DynamicVars["VulnerablePower"].UpgradeValueBy(GohanBalance.FuriousRoarAwakenedVulnerableUpgrade);
    }
}
