using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace GohanMod.GohanCode.Cards;

/// <summary>
/// 独立基值 + 动态加成变量，供双态牌两面各自按不同成长属性缩放时使用。
/// </summary>
public class GohanScalingVar : DynamicVar
{
    private readonly Func<CardModel, decimal> _bonusCalc;

    public GohanScalingVar(string name, decimal baseValue, Func<CardModel, decimal> bonusCalc)
        : base(name, baseValue)
    {
        _bonusCalc = bonusCalc;
    }

    public decimal Calculate(CardModel card)
    {
        var bonus = CombatManager.Instance.IsInProgress && card.IsMutable && card.CombatState != null
            ? _bonusCalc(card)
            : 0m;
        return BaseValue + bonus;
    }

    public override void UpdateCardPreview(CardModel card, CardPreviewMode previewMode, Creature target, bool runGlobalHooks)
    {
        PreviewValue = Calculate(card);
    }
}

public sealed class GohanScalingDamageVar : GohanScalingVar
{
    public ValueProp Props { get; }

    public GohanScalingDamageVar(string name, decimal baseValue, ValueProp props, Func<CardModel, decimal> bonusCalc)
        : base(name, baseValue, bonusCalc)
    {
        Props = props;
    }

    public override void UpdateCardPreview(CardModel card, CardPreviewMode previewMode, Creature target, bool runGlobalHooks)
    {
        var enchantment = card.Enchantment;
        if (enchantment != null)
        {
            var enchantedBase = BaseValue;
            enchantedBase += enchantment.EnchantDamageAdditive(enchantedBase, Props);
            enchantedBase *= enchantment.EnchantDamageMultiplicative(enchantedBase, Props);
            enchantedBase = Math.Max(enchantedBase, 0m);
            if (card.IsEnchantmentPreview)
            {
                PreviewValue = enchantedBase;
            }
            else
            {
                EnchantedValue = enchantedBase;
            }
        }

        var num = Calculate(card);
        if (runGlobalHooks)
        {
            var combatState = card.CombatState ?? card.Owner.Creature.CombatState;
            PreviewValue = Hook.ModifyDamage(
                card.Owner.RunState,
                combatState,
                target,
                card.Owner.Creature,
                num,
                Props,
                card,
                null,
                ModifyDamageHookType.All,
                previewMode,
                out _);
        }
        else if (!card.IsEnchantmentPreview)
        {
            if (enchantment != null)
            {
                num += enchantment.EnchantDamageAdditive(num, Props);
                num *= enchantment.EnchantDamageMultiplicative(num, Props);
            }

            PreviewValue = num;
        }

        PreviewValue = Math.Max(PreviewValue, 0m);
    }
}

public sealed class GohanScalingBlockVar : GohanScalingVar
{
    public ValueProp Props { get; }

    public GohanScalingBlockVar(string name, decimal baseValue, ValueProp props, Func<CardModel, decimal> bonusCalc)
        : base(name, baseValue, bonusCalc)
    {
        Props = props;
    }

    public override void UpdateCardPreview(CardModel card, CardPreviewMode previewMode, Creature target, bool runGlobalHooks)
    {
        var enchantment = card.Enchantment;
        if (enchantment != null)
        {
            var enchantedBase = BaseValue;
            enchantedBase += enchantment.EnchantBlockAdditive(enchantedBase);
            enchantedBase *= enchantment.EnchantBlockMultiplicative(enchantedBase);
            if (card.IsEnchantmentPreview)
            {
                PreviewValue = enchantedBase;
            }
            else
            {
                EnchantedValue = enchantedBase;
            }
        }

        var num = Calculate(card);
        if (runGlobalHooks)
        {
            PreviewValue = Hook.ModifyBlock(
                card.CombatState,
                card.Owner.Creature,
                num,
                Props,
                card,
                null,
                out _);
        }
        else if (!card.IsEnchantmentPreview)
        {
            if (enchantment != null)
            {
                num += enchantment.EnchantBlockAdditive(num);
                num *= enchantment.EnchantBlockMultiplicative(num);
            }

            PreviewValue = num;
        }
    }
}
