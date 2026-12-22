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

/// <summary>由 GohanRagePower 在狂暴达到门槛时发放，每场一次。</summary>
public class GohanBeastTransform() : GohanCard(GohanBalance.BeastTransformCost, CardType.Skill, CardRarity.Ancient, TargetType.Self)
{
    private const string StrengthKey = "Strength";
    private const string DexterityKey = "Dexterity";
    private const string BonusStrengthKey = "BonusStrength";
    private const string BonusDexterityKey = "BonusDexterity";
    private const string EnergyKey = "Energy";
    private const string DrawKey = "Draw";

    protected override string ArtName => "gohan_beast_transform";
    protected override string PlaceholderArtName => "gohan_burst_masenko";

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

            return !GohanFormState.IsBeast(Owner.Creature);
        }
    }

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar(StrengthKey, GohanBalance.BeastStrength),
        new DynamicVar(DexterityKey, GohanBalance.BeastDexterity),
        new DynamicVar(BonusStrengthKey, GohanBalance.BeastExhaustBonusStrengthPerCard),
        new DynamicVar(BonusDexterityKey, GohanBalance.BeastExhaustBonusDexterityPerCard),
        new EnergyVar(EnergyKey, GohanBalance.BeastMaxEnergyBonus),
        new DynamicVar(DrawKey, GohanBalance.BeastExtraDrawPerTurn),
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        HoverTipFactory.FromPower<StrengthPower>(),
        HoverTipFactory.FromPower<DexterityPower>(),
        HoverTipFactory.FromPower<BeastFormPower>(),
        HoverTipFactory.FromCard<GohanUltimateMasenko>(),
    ];

    protected override async Task OnPlayCard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var creature = Owner.Creature;
        if (GohanFormState.IsBeast(creature))
        {
            return;
        }

        // 消耗手牌中所有双态牌（兼容遗留单面牌枚举）。
        var toExhaust = PileType.Hand.GetPile(Owner).Cards
            .Where(static c => c is GohanCard { CardKind: GohanCardKind.Dual or GohanCardKind.Timid or GohanCardKind.Awakened })
            .ToList();

        var exhaustedCount = 0;
        foreach (var card in toExhaust)
        {
            if (!creature.IsAlive || !CombatManager.Instance.IsInProgress)
            {
                return;
            }

            if (card.Pile?.Type == PileType.Hand)
            {
                await CardCmd.Exhaust(choiceContext, card);
                exhaustedCount++;
            }
        }

        if (!creature.IsAlive || !CombatManager.Instance.IsInProgress)
        {
            return;
        }

        if (creature.HasPower<GohanRagePower>())
        {
            await PowerCmd.Remove<GohanRagePower>(creature);
        }

        await GohanFormStats.ClearSupersededFormsAsync(
            creature,
            removeCellSuperSaiyan2: true,
            removeUltimate: true,
            removeSaiyamanSuit: true);
        await PowerCmd.Apply<BeastFormPower>(choiceContext, creature, 1m, creature, this);

        if (exhaustedCount > 0 && creature.IsAlive && CombatManager.Instance.IsInProgress
            && creature.GetPower<BeastFormPower>() is { } beast)
        {
            await beast.AddBurnBonusAsync(
                choiceContext,
                exhaustedCount * GohanBalance.BeastExhaustBonusStrengthPerCard,
                exhaustedCount * GohanBalance.BeastExhaustBonusDexterityPerCard,
                this);
        }

        if (creature.IsAlive && CombatManager.Instance.IsInProgress)
        {
            await PotentialTrackerPower.DeliverOrQueueCardAsync<GohanUltimateMasenko>(Owner);
        }
    }

    protected override void OnUpgrade()
    {
        AddKeyword(CardKeyword.Retain);
    }
}
