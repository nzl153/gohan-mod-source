using MegaCrit.Sts2.Core.Localization;
using BaseLib.Utils;
using GohanMod.GohanCode.Potential;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace GohanMod.GohanCode.Cards.Token;

/// <summary>娜美克星阶段首次潜力爆发时由 PotentialTrackerPower 发放。</summary>
public class GohanAngryHeadbutt() : GohanCard(GohanBalance.AngryHeadbuttCost, CardType.Attack, CardRarity.Ancient, TargetType.AnyEnemy)
{
    private const string PotentialCostKey = "PotentialCost";

    protected override string ArtName => "gohan_angry_headbutt";

    // 消耗跟着潜力爆发门槛走：平时 10 层，「悟空的信任」生效时 8 层。
    private int PotentialCost =>
        IsMutable && Owner?.Creature is { } creature
            ? PotentialTrackerPower.BurstThresholdFor(creature)
            : DynamicVars[PotentialCostKey].IntValue;

    public override int ExplicitRequiredPotential => PotentialCost;

    protected override void AddExtraArgsToDescription(LocString description) =>
        description.Add(PotentialCostKey, PotentialCost);

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    public override bool CanBeGeneratedInCombat => false;
    public override bool CanBeGeneratedByModifiers => false;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar(PotentialCostKey, GohanBalance.AngryHeadbuttPotentialCost),
        new DamageVar(GohanBalance.AngryHeadbuttDamage, ValueProp.Move),
        new PowerVar<VulnerablePower>(GohanBalance.AngryHeadbuttVulnerable),
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HoverTipFactory.FromPower<VulnerablePower>()];

    protected override async Task OnPlayCard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        // 重放等绕过可打性检查的路径：潜力不够就整张落空，不少扣也不出伤害。
        var cost = PotentialCost;
        if (PotentialPower.Get(Owner.Creature) < cost)
        {
            return;
        }

        await PotentialPower.SpendAsync(choiceContext, Owner.Creature, cost, this);
        if (!Owner.Creature.IsAlive || !CombatManager.Instance.IsInProgress)
        {
            return;
        }

        await CommonActions.CardAttack(this, cardPlay).Execute(choiceContext);
        if (cardPlay.Target is { IsAlive: true } target && CombatManager.Instance.IsInProgress)
        {
            await PowerCmd.Apply<VulnerablePower>(choiceContext, [target], DynamicVars["VulnerablePower"].BaseValue, Owner.Creature, this);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(GohanBalance.AngryHeadbuttUpgradeDamageBonus);
    }
}
