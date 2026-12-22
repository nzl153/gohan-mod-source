using GohanMod.GohanCode.Forms;
using GohanMod.GohanCode.Pets;
using GohanMod.GohanCode.Powers;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace GohanMod.GohanCode.Cards.Token;

/// <summary>GotenGuardPower 发放此牌，伤害施加者是悟天。</summary>
public class GohanGotenAttack() : GohanCard(GohanBalance.GotenAttackCost, CardType.Attack, CardRarity.Token, TargetType.AnyEnemy)
{
    protected override string ArtName => "gohan_goten_attack";
    protected override string PlaceholderArtName => "gohan_ki_blast";

    public override int MaxUpgradeLevel => 0;

    public override IEnumerable<CardKeyword> CanonicalKeywords =>
    [
        CardKeyword.Exhaust,
        CardKeyword.Ethereal,
    ];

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

            return GohanFormState.IsGotenPresent(Owner.Creature);
        }
    }

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new GotenDamageVar(ValueProp.Move),
    ];

    protected override void AddExtraArgsToDescription(LocString description)
    {
        var isSuperSaiyan = IsMutable
            && CombatState != null
            && CombatManager.Instance.IsInProgress
            && GohanFormState.IsGotenSuperSaiyan(Owner.Creature);
        description.Add("IsSuperSaiyan", isSuperSaiyan ? 1 : 0);
    }

    protected override async Task OnPlayCard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var goten = GohanFormState.GetAliveGoten(Owner.Creature);
        if (goten == null || cardPlay.Target == null || !cardPlay.Target.IsAlive)
        {
            return;
        }

        var isSuperSaiyan = goten.HasPower<GotenSuperSaiyanPower>();
        var damage = GotenSummonHelper.CalculateGotenAttackDamage(Owner, isSuperSaiyan);
        VfxCmd.PlayOnCreatureCenter(cardPlay.Target, "vfx/vfx_attack_blunt");
        await CreatureCmd.Damage(
            choiceContext,
            cardPlay.Target,
            damage,
            ValueProp.Move,
            goten,
            this,
            cardPlay);
    }
}
