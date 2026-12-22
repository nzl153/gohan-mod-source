using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;

namespace GohanMod.GohanCode.Cards.Token;

/// <summary>由 GriefPower 在悲愤达到门槛时发放。</summary>
public class GohanRisingTears() : GohanCard(GohanBalance.RisingTearsCost, CardType.Skill, CardRarity.Token, TargetType.Self)
{
    private const string HealPercentKey = "HealPercent";
    private const string CalculatedHealKey = "CalculatedHeal";

    protected override string ArtName => "gohan_rising_tears";
    protected override string PlaceholderArtName => "gohan_rest_and_recover";

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    public override bool CanBeGeneratedInCombat => false;
    public override bool CanBeGeneratedByModifiers => false;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar(HealPercentKey, GohanBalance.RisingTearsHealPercent),
        new CalculationBaseVar(0m),
        new CalculationExtraVar(1m),
        new CalculatedVar(CalculatedHealKey).WithMultiplier(
            static (card, _) => CalculateHealAmount(card.Owner.Creature.MaxHp)),
        new PowerVar<StrengthPower>(GohanBalance.RisingTearsStrength),
        new PowerVar<DexterityPower>(GohanBalance.RisingTearsDexterity),
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        HoverTipFactory.FromPower<StrengthPower>(),
        HoverTipFactory.FromPower<DexterityPower>(),
    ];

    protected override async Task OnPlayCard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var creature = Owner.Creature;
        var healAmount = CalculateHealAmount(creature.MaxHp);
        await CreatureCmd.Heal(creature, healAmount);
        if (!creature.IsAlive || !CombatManager.Instance.IsInProgress)
        {
            return;
        }

        await PowerCmd.Apply<StrengthPower>(choiceContext, creature, DynamicVars.Strength.IntValue, creature, this);
        if (!creature.IsAlive || !CombatManager.Instance.IsInProgress)
        {
            return;
        }

        await PowerCmd.Apply<DexterityPower>(choiceContext, creature, DynamicVars.Dexterity.IntValue, creature, this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Strength.UpgradeValueBy(GohanBalance.RisingTearsUpgradeStrengthBonus);
        DynamicVars.Dexterity.UpgradeValueBy(GohanBalance.RisingTearsUpgradeDexterityBonus);
    }

    private static int CalculateHealAmount(int maxHp) =>
        Math.Max(1, (int)(maxHp * (GohanBalance.RisingTearsHealPercent / 100m)));
}
