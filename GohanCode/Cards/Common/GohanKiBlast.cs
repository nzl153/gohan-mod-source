using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace GohanMod.GohanCode.Cards.Common;

public class GohanKiBlast()
    : GohanDualCard(GohanBalance.KiBlastCost, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    private const string TimidDrawKey = "TimidDraw";
    private const string AwakenedDrawKey = "AwakenedDraw";

    protected override string ArtName => "gohan_ki_blast";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new PowerVar<VulnerablePower>(GohanBalance.KiBlastTimidVulnerable),
        new CardsVar(TimidDrawKey, GohanBalance.KiBlastTimidDraw),
        new DamageVar(GohanBalance.KiBlastDamage, ValueProp.Move),
        new CardsVar(AwakenedDrawKey, GohanBalance.KiBlastFallBackDraw),
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        HoverTipFactory.FromPower<VulnerablePower>(),
    ];

    protected override async Task OnPlayTimid(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var target = ResolveSingleEnemyTarget(cardPlay.Target);
        if (target != null)
        {
            await PowerCmd.Apply<VulnerablePower>(
                choiceContext,
                target,
                DynamicVars["VulnerablePower"].BaseValue,
                Owner.Creature,
                this);
        }

        if (!Owner.Creature.IsAlive || !CombatManager.Instance.IsInProgress)
        {
            return;
        }

        await CardPileCmd.Draw(choiceContext, DynamicVars[TimidDrawKey].BaseValue, Owner);
    }

    protected override async Task OnPlayAwakened(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var target = ResolveSingleEnemyTarget(cardPlay.Target);
        if (target == null)
        {
            return;
        }

        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .FromCard(this, cardPlay)
            .Targeting(target)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);
    }

    protected override async Task OnFellBackToTimid(PlayerChoiceContext choiceContext)
    {
        await CardPileCmd.Draw(choiceContext, DynamicVars[AwakenedDrawKey].BaseValue, Owner);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["VulnerablePower"].UpgradeValueBy(GohanBalance.KiBlastTimidVulnerableUpgrade);
        DynamicVars.Damage.UpgradeValueBy(GohanBalance.KiBlastUpgradeDamageBonus);
    }
}
