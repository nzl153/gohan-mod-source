using GohanMod.GohanCode.Forms;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace GohanMod.GohanCode.Pets;

/// <summary>
/// 悟天攻击动态伤害变量：按学识实时计算基础伤害（5 + 学识÷2，超赛翻倍），
/// 并以悟天本人为 dealer 走 <see cref="Hook.ModifyDamage"/>，确保悟饭的虚弱不影响预览与结算，同时正常吃敌方易伤等减益。
/// </summary>
public sealed class GotenDamageVar : DynamicVar
{
    public const string DefaultName = "GotenDamage";

    public ValueProp Props { get; }

    public GotenDamageVar(ValueProp props = ValueProp.Move)
        : base(DefaultName, 0m)
    {
        Props = props;
    }

    public override void UpdateCardPreview(
        CardModel card,
        CardPreviewMode previewMode,
        Creature target,
        bool runGlobalHooks)
    {
        if (!card.IsMutable || card.CombatState == null)
        {
            PreviewValue = 0m;
            return;
        }

        var goten = GohanFormState.GetAliveGoten(card.Owner.Creature);
        var isSuperSaiyan = goten?.HasPower<Powers.GotenSuperSaiyanPower>() == true;
        decimal damage = GotenSummonHelper.CalculateGotenAttackDamage(card.Owner, isSuperSaiyan);

        if (runGlobalHooks)
        {
            damage = Hook.ModifyDamage(
                card.Owner.RunState,
                card.CombatState,
                target,
                goten,
                damage,
                Props,
                card,
                null,
                ModifyDamageHookType.All,
                previewMode,
                out _);
        }

        PreviewValue = Math.Max(damage, 0m);
    }
}
