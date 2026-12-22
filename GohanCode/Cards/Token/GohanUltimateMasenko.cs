using GohanMod.GohanCode.Powers;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace GohanMod.GohanCode.Cards.Token;

/// <summary>变身野兽饭后发放。类名沿用旧名以保留卡牌 ID。</summary>
public class GohanUltimateMasenko()
    : GohanCard(GohanBalance.UltimateMasenkoCost, CardType.Attack, CardRarity.Token, TargetType.AllEnemies)
{
    private const string DamageKey = "Damage";

    protected override string ArtName => "gohan_ultimate_masenko";
    protected override string PlaceholderArtName => "gohan_special_beam_cannon";

    public override bool CanBeGeneratedInCombat => false;
    public override bool CanBeGeneratedByModifiers => false;

    protected override bool IsPlayable =>
        base.IsPlayable && (!IsMutable || CombatState == null || Owner.Creature.HasPower<BeastFormPower>());

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar(DamageKey, GohanBalance.UltimateMasenkoDamage),
    ];

    protected override async Task OnPlayCard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<UltimateMasenkoPower>(
            choiceContext,
            Owner.Creature,
            DynamicVars[DamageKey].IntValue,
            Owner.Creature,
            this);

        if (CombatManager.Instance.IsInProgress)
        {
            PlayerCmd.EndTurn(Owner, canBackOut: false);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars[DamageKey].UpgradeValueBy(GohanBalance.UltimateMasenkoUpgradeDamageBonus);
    }
}
