using GohanMod.GohanCode.Cards.Status;
using GohanMod.GohanCode.Growth;
using GohanMod.GohanCode.Relics;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace GohanMod.GohanCode.Events;

/// <summary>荒野里的六个月：比克把小悟饭丢进荒野。</summary>
public sealed class GohanWildernessEvent : GohanEventBase
{
    protected override string ArtName => "gohan_wilderness";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("HpLoss", GohanBalance.WildernessHpLoss),
        new DynamicVar("Train", GohanBalance.WildernessTrainGain),
        new DynamicVar("Study", GohanBalance.WildernessStudyGain),
        new DynamicVar("MaxHpLoss", GohanBalance.WildernessCapeMaxHpLoss),
    ];

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
    [
        GohanOnly(EndureAsync, "ENDURE").ThatDoesDamage(GohanBalance.WildernessHpLoss),
        GohanOnly(ReadAsync, "READ"),
        GohanOnly(CapeAsync, "CAPE").ThatDecreasesMaxHp(GohanBalance.WildernessCapeMaxHpLoss).WithRelic<PiccoloCape>(Owner),
        Anyone(WatchAsync, "WATCH").ThatDoesDamage(GohanBalance.WildernessHpLoss),
        Anyone(() => Finish("LEAVE"), "LEAVE"),
    ];

    private async Task EndureAsync()
    {
        await LoseHp(GohanBalance.WildernessHpLoss);
        GohanGrowth.AddTrain(Owner, GohanBalance.WildernessTrainGain);
        await Finish("ENDURE");
    }

    private async Task ReadAsync()
    {
        GohanGrowth.AddStudy(Owner, GohanBalance.WildernessStudyGain);
        var fear = Owner.RunState.CreateCard<GohanFear>(Owner);
        CardCmd.PreviewCardPileAdd(await CardPileCmd.Add(fear, PileType.Deck), 1.2f, CardPreviewStyle.EventLayout);
        await Finish("READ");
    }

    private async Task CapeAsync()
    {
        await LoseMaxHp(GohanBalance.WildernessCapeMaxHpLoss);
        await RelicCmd.Obtain<PiccoloCape>(Owner);
        await Finish("CAPE");
    }

    private async Task WatchAsync()
    {
        await LoseHp(GohanBalance.WildernessHpLoss);
        if (!Owner.Creature.IsAlive)
        {
            return;
        }

        var card = (await CardSelectCmd.FromDeckForUpgrade(Owner, new CardSelectorPrefs(CardSelectorPrefs.UpgradeSelectionPrompt, GohanBalance.WildernessUpgradeCount))).FirstOrDefault();
        if (card != null)
        {
            CardCmd.Upgrade(card, CardPreviewStyle.EventLayout);
        }

        await Finish("WATCH");
    }
}
