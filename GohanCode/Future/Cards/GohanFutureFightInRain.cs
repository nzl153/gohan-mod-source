using GohanMod.GohanCode.Cards;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace GohanMod.GohanCode.Future.Cards;

public class GohanFutureFightInRain()
    : GohanCard(GohanBalance.FutureFightInRainCost, CardType.Attack, CardRarity.Token, TargetType.AnyEnemy)
{
    private const string ResolveKey = "Resolve";

    protected override string ArtName => "gohan_future_fight_in_rain";
    protected override string PlaceholderArtName => "gohan_straight_punch";

    public override bool CanBeGeneratedInCombat => false;
    public override bool CanBeGeneratedByModifiers => false;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(GohanBalance.FutureFightInRainDamage, ValueProp.Move),
        new PowerVar<ResolvePower>(ResolveKey, GohanBalance.FutureFightInRainResolveGain),
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        HoverTipFactory.FromPower<ResolvePower>(),
    ];

    protected override async Task OnPlayCard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Target != null)
        {
            await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
                .FromCard(this, cardPlay)
                .Targeting(cardPlay.Target)
                .WithHitFx("vfx/vfx_attack_blunt")
                .Execute(choiceContext);
        }

        if (Owner.Creature.IsAlive && CombatManager.Instance.IsInProgress)
        {
            await ResolvePower.AddAsync(choiceContext, Owner.Creature, DynamicVars[ResolveKey].IntValue, this);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(GohanBalance.FutureFightInRainUpgradeDamageBonus);
    }
}
