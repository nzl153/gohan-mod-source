using BaseLib.Utils;
using GohanMod.GohanCode.Powers;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace GohanMod.GohanCode.Cards.Common;

public class GohanBukujutsu()
    : GohanDualCard(GohanBalance.BukujutsuCost, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    private const string TimidDrawKey = "TimidDraw";
    private const string AwakenedDrawKey = "AwakenedDraw";
    private const string NextAttackBonusKey = "NextAttackBonus";

    protected override string ArtName => "gohan_bukujutsu";
    public override bool GainsBlock => true;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new BlockVar(GohanBalance.BukujutsuTimidBlock, ValueProp.Move),
        new CardsVar(TimidDrawKey, GohanBalance.BukujutsuTimidDraw),
        new CardsVar(AwakenedDrawKey, GohanBalance.BukujutsuAwakenedDraw),
        new PowerVar<FlightMomentumPower>(NextAttackBonusKey, GohanBalance.BukujutsuAwakenedNextAttackBonus),
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        HoverTipFactory.FromPower<FlightMomentumPower>(),
    ];

    protected override async Task OnPlayTimid(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CommonActions.CardBlock(this, cardPlay);
        if (!Owner.Creature.IsAlive || !CombatManager.Instance.IsInProgress)
        {
            return;
        }

        await CardPileCmd.Draw(choiceContext, DynamicVars[TimidDrawKey].BaseValue, Owner);
    }

    protected override async Task OnPlayAwakened(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CardPileCmd.Draw(choiceContext, DynamicVars[AwakenedDrawKey].BaseValue, Owner);
        if (!Owner.Creature.IsAlive || !CombatManager.Instance.IsInProgress)
        {
            return;
        }

        await PowerCmd.Apply<FlightMomentumPower>(
            choiceContext,
            Owner.Creature,
            DynamicVars[NextAttackBonusKey].BaseValue,
            Owner.Creature,
            this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(GohanBalance.BukujutsuTimidBlockUpgrade);
        DynamicVars[NextAttackBonusKey].UpgradeValueBy(GohanBalance.BukujutsuAwakenedNextAttackUpgrade);
    }
}
