using GohanMod.GohanCode.Growth;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Rooms;

namespace GohanMod.GohanCode.Relics;

public sealed class ChiChiBento : GohanRelic
{
    public override RelicRarity Rarity => RelicRarity.Common;
    protected override string ArtName => "chichi_bento";

    protected override IEnumerable<DynamicVar> CanonicalVars => [new HealVar(GohanBalance.ChiChiBentoHeal)];

    public override decimal ModifyRestSiteHealAmount(Creature creature, decimal amount) =>
        creature.Player == Owner ? amount + DynamicVars.Heal.BaseValue : amount;

    public override Task AfterRestSiteHeal(Player player, bool isMimicked)
    {
        if (player != Owner)
        {
            return Task.CompletedTask;
        }

        Flash();
        if (GohanGrowth.GetBaseStudy(player) <= GohanGrowth.GetTrain(player))
        {
            GohanGrowth.AddStudy(player, GohanBalance.ChiChiBentoGrowthGain);
        }
        else
        {
            GohanGrowth.AddTrain(player, GohanBalance.ChiChiBentoGrowthGain);
        }

        Status = RelicStatus.Normal;
        return Task.CompletedTask;
    }

    public override IReadOnlyList<LocString> ModifyExtraRestSiteHealText(Player player, IReadOnlyList<LocString> currentExtraText)
    {
        if (!LocalContext.IsMe(Owner) || AdditionalRestSiteHealText is not { } text)
        {
            return currentExtraText;
        }

        return [.. currentExtraText, text];
    }

    public override Task AfterRoomEntered(AbstractRoom room)
    {
        Status = room is RestSiteRoom ? RelicStatus.Active : RelicStatus.Normal;
        return Task.CompletedTask;
    }
}
