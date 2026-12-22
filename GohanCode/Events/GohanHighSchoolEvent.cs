using GohanMod.GohanCode.Cards.Rare;
using GohanMod.GohanCode.Growth;
using GohanMod.GohanCode.Relics;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace GohanMod.GohanCode.Events;

/// <summary>橙星高中开学。</summary>
public sealed class GohanHighSchoolEvent : GohanEventBase
{
    protected override string ArtName => "gohan_high_school";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("Study", GohanBalance.HighSchoolStudyGain),
        new DynamicVar("Heal", GohanBalance.HighSchoolHeal),
        new DynamicVar("Gold", GohanBalance.HighSchoolCafeteriaGold),
    ];

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
    [
        GohanOnly(ClassAsync, "CLASS"),
        GohanOnly(SaiyamanAsync, "SAIYAMAN"),
        // 已经有手表就不能再拿一块。
        new EventOption(this, OwnerIsGohan && Owner.GetRelic<SaiyamanWatch>() == null ? VidelAsync : null, OptionKey("VIDEL")).WithRelic<SaiyamanWatch>(Owner),
        Anyone(CafeteriaAsync, "CAFETERIA"),
    ];

    private async Task ClassAsync()
    {
        GohanGrowth.AddStudy(Owner, GohanBalance.HighSchoolStudyGain);
        var upgradableCards = PileType.Deck.GetPile(Owner).Cards
            .Where(static c => c.IsUpgradable)
            .ToList();
        if (upgradableCards.Count > 0)
        {
            CardCmd.Upgrade(Rng.NextItem(upgradableCards), CardPreviewStyle.EventLayout);
        }

        await Finish("CLASS");
    }

    private async Task SaiyamanAsync()
    {
        var card = Owner.RunState.CreateCard<GohanGreatSaiyamanArrives>(Owner);
        CardCmd.PreviewCardPileAdd(await CardPileCmd.Add(card, PileType.Deck), 1.2f, CardPreviewStyle.EventLayout);
        await Finish("SAIYAMAN");
    }

    private async Task VidelAsync()
    {
        await CreatureCmd.Heal(Owner.Creature, GohanBalance.HighSchoolHeal);
        await RelicCmd.Obtain<SaiyamanWatch>(Owner);
        await Finish("VIDEL");
    }

    private async Task CafeteriaAsync()
    {
        await PlayerCmd.GainGold(GohanBalance.HighSchoolCafeteriaGold, Owner);
        await Finish("CAFETERIA");
    }
}
