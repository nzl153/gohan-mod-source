using MegaCrit.Sts2.Core.Localization;
using GohanMod.GohanCode.Cards.Token;
using GohanMod.GohanCode.Forms;
using GohanMod.GohanCode.Potential;
using GohanMod.GohanCode.Powers;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;

namespace GohanMod.GohanCode.Cards.Ancient;

/// <summary>成年均衡线或锻炼线由 PotentialTrackerPower 首次爆发时发放。</summary>
public class GohanUltimateTransform() : GohanCard(GohanBalance.UltimateTransformCost, CardType.Skill, CardRarity.Ancient, TargetType.Self)
{
    private const string PotentialCostKey = "PotentialCost";
    private const string StrengthKey = "Strength";
    private const string DexterityKey = "Dexterity";
    private const string EnergyKey = "Energy";
    private const string DrawKey = "Draw";

    protected override string ArtName => "gohan_ultimate_transform";
    protected override string PlaceholderArtName => "gohan_gurus_awakening";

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

    protected override bool IsPlayable
    {
        get
        {
            if (!base.IsPlayable)
            {
                return false;
            }

            if (!IsMutable || CombatState == null)
            {
                return true;
            }

            return !GohanFormState.IsUltimate(Owner.Creature) && !GohanFormState.IsBeast(Owner.Creature);
        }
    }

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar(PotentialCostKey, GohanBalance.UltimateTransformPotentialCost),
        new DynamicVar(StrengthKey, GohanBalance.UltimateStrength),
        new DynamicVar(DexterityKey, GohanBalance.UltimateDexterity),
        new EnergyVar(EnergyKey, GohanBalance.UltimateMaxEnergyBonus),
        new DynamicVar(DrawKey, GohanBalance.UltimateExtraDrawPerTurn),
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        HoverTipFactory.FromPower<StrengthPower>(),
        HoverTipFactory.FromPower<DexterityPower>(),
        HoverTipFactory.FromPower<UltimateFormPower>(),
        HoverTipFactory.FromCard<GohanIsThatAll>(),
    ];

    protected override async Task OnPlayCard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var creature = Owner.Creature;
        var cost = PotentialCost;
        // 重放等绕过可打性检查的路径：潜力不足或已处于神饭/野兽时直接落空。
        if (PotentialPower.Get(creature) < cost
            || GohanFormState.IsUltimate(creature)
            || GohanFormState.IsBeast(creature))
        {
            return;
        }

        await PotentialPower.SpendAsync(choiceContext, creature, cost, this);
        if (!creature.IsAlive || !CombatManager.Instance.IsInProgress)
        {
            return;
        }

        await GohanFormStats.ClearSupersededFormsAsync(
            creature,
            removeCellSuperSaiyan2: true,
            removeUltimate: false,
            removeSaiyamanSuit: true);
        await PowerCmd.Apply<UltimateFormPower>(choiceContext, creature, 1m, creature, this);

        if (creature.IsAlive && CombatManager.Instance.IsInProgress)
        {
            await PotentialTrackerPower.DeliverOrQueueCardAsync<GohanIsThatAll>(Owner);
        }
    }

    protected override void OnUpgrade()
    {
        AddKeyword(CardKeyword.Retain);
    }
}
