using GohanMod.GohanCode.Growth;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace GohanMod.GohanCode.Events;

/// <summary>老界王神的仪式：解放潜力要等很久，Z 剑就插在一旁。</summary>
public sealed class GohanElderKaiEvent : GohanEventBase
{
    protected override string ArtName => "gohan_elder_kai";

    private int MaxHpLoss => (Owner?.Creature.MaxHp ?? 0) * GohanBalance.ElderKaiMaxHpLossPercent / 100;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("Percent", GohanBalance.ElderKaiMaxHpLossPercent),
        new DynamicVar("Potential", GohanBalance.ElderKaiPotentialPerCombat),
        new DynamicVar("HpLoss", GohanBalance.ElderKaiSwordHpLoss),
        new DynamicVar("Heal", GohanBalance.ElderKaiWatchHeal),
    ];

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
    [
        GohanOnly(WaitAsync, "WAIT").ThatDecreasesMaxHp(MaxHpLoss),
        Anyone(SwordAsync, "SWORD").ThatDoesDamage(GohanBalance.ElderKaiSwordHpLoss),
        Anyone(WatchAsync, "WATCH"),
        Anyone(() => Finish("LEAVE"), "LEAVE"),
    ];

    private async Task WaitAsync()
    {
        await LoseMaxHp(MaxHpLoss);
        GohanGrowth.GrantElderKai(Owner, GohanBalance.ElderKaiPotentialPerCombat);
        await Finish("WAIT");
    }

    private async Task SwordAsync()
    {
        if (Rng.NextBool())
        {
            await RelicCmd.Obtain(RelicFactory.PullNextRelicFromFront(Owner, RelicRarity.Rare).ToMutable(), Owner);
            await Finish("SWORD_WIN");
            return;
        }

        await LoseHp(GohanBalance.ElderKaiSwordHpLoss);
        await Finish("SWORD_LOSE");
    }

    private async Task WatchAsync()
    {
        await CreatureCmd.Heal(Owner.Creature, GohanBalance.ElderKaiWatchHeal);
        await Finish("WATCH");
    }
}
