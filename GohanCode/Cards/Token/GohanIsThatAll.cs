using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace GohanMod.GohanCode.Cards.Token;

/// <summary>变身神饭后发放，格挡按实际未被格挡的伤害计算。</summary>
public class GohanIsThatAll()
    : GohanCard(GohanBalance.IsThatAllCost, CardType.Attack, CardRarity.Ancient, TargetType.AnyEnemy)
{
    protected override string ArtName => "gohan_is_that_all";
    protected override string PlaceholderArtName => "gohan_battle_instinct";

    public override bool GainsBlock => true;
    public override bool CanBeGeneratedInCombat => false;
    public override bool CanBeGeneratedByModifiers => false;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(GohanBalance.IsThatAllDamage, ValueProp.Move),
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        HoverTipFactory.Static(StaticHoverTip.Block),
    ];

    protected override async Task OnPlayCard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Target == null)
        {
            return;
        }

        var attack = await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .FromCard(this, cardPlay)
            .Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_blunt", null, "blunt_attack.mp3")
            .Execute(choiceContext);

        var unblocked = attack.Results
            .SelectMany(static list => list)
            .Sum(static r => r.UnblockedDamage);

        if (unblocked > 0 && Owner.Creature.IsAlive && CombatManager.Instance.IsInProgress)
        {
            await CreatureCmd.GainBlock(
                Owner.Creature,
                unblocked,
                ValueProp.Unpowered | ValueProp.Move,
                cardPlay);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(GohanBalance.IsThatAllUpgradeDamageBonus);
    }
}
