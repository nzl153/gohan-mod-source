using GohanMod.GohanCode.Growth;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.ValueProps;

namespace GohanMod.GohanCode.Cards.Uncommon;

public class GohanDoctoralThesis()
    : GohanDualCard(GohanBalance.DoctoralThesisCost, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    private const string TimidDrawKey = "TimidDraw";
    private const string AwakenedBlockKey = "AwakenedBlock";
    private const string IncreaseKey = "Increase";

    private int _bonusBlock;

    protected override string ArtName => "gohan_doctoral_thesis";
    public override bool GainsBlock => true;
    protected override bool ExhaustsOnAwakenedPlay => true;

    [SavedProperty]
    public int BonusBlock
    {
        get => _bonusBlock;
        set
        {
            AssertMutable();
            _bonusBlock = value;
            UpdateAwakenedBlockBase();
        }
    }

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new EnergyVar(GohanBalance.DoctoralThesisTimidNextEnergy),
        new GohanScalingVar(
            TimidDrawKey,
            GohanBalance.DoctoralThesisTimidBaseDraw,
            static card => GohanGrowth.GetStudy(card.Owner) / GohanBalance.DoctoralThesisTimidStudyDivisor),
        new GohanScalingBlockVar(
            AwakenedBlockKey,
            GohanBalance.DoctoralThesisAwakenedBlock,
            ValueProp.Move,
            static card => GohanGrowth.GetTrainScalingBonus(card.Owner)),
        new IntVar(IncreaseKey, GohanBalance.DoctoralThesisPermanentBlockGain),
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        EnergyHoverTip,
        HoverTipFactory.Static(StaticHoverTip.Block),
    ];

    protected override async Task OnPlayTimid(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<EnergyNextTurnPower>(
            choiceContext,
            Owner.Creature,
            DynamicVars.Energy.BaseValue,
            Owner.Creature,
            this);

        if (!Owner.Creature.IsAlive || !CombatManager.Instance.IsInProgress)
        {
            return;
        }

        var nextDraw = ((GohanScalingVar)DynamicVars[TimidDrawKey]).Calculate(this);
        await PowerCmd.Apply<DrawCardsNextTurnPower>(
            choiceContext,
            Owner.Creature,
            nextDraw,
            Owner.Creature,
            this);
    }

    protected override async Task OnPlayAwakened(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var blockVar = (GohanScalingBlockVar)DynamicVars[AwakenedBlockKey];
        await CreatureCmd.GainBlock(Owner.Creature, blockVar.Calculate(this), blockVar.Props, cardPlay);

        var gain = DynamicVars[IncreaseKey].IntValue;
        BuffFromPlay(gain);
        (DeckVersion as GohanDoctoralThesis)?.BuffFromPlay(gain);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Energy.UpgradeValueBy(GohanBalance.DoctoralThesisTimidNextEnergyUpgrade);
        DynamicVars[AwakenedBlockKey].UpgradeValueBy(GohanBalance.DoctoralThesisAwakenedBlockUpgrade);
        DynamicVars[IncreaseKey].UpgradeValueBy(GohanBalance.DoctoralThesisPermanentBlockGainUpgrade);
    }

    protected override void AfterDowngraded()
    {
        UpdateAwakenedBlockBase();
    }

    private void BuffFromPlay(int extraBlock)
    {
        BonusBlock += extraBlock;
    }

    private void UpdateAwakenedBlockBase()
    {
        var upgradeBonus = IsUpgraded ? GohanBalance.DoctoralThesisAwakenedBlockUpgrade : 0;
        DynamicVars[AwakenedBlockKey].BaseValue = GohanBalance.DoctoralThesisAwakenedBlock + upgradeBonus + _bonusBlock;
    }
}
