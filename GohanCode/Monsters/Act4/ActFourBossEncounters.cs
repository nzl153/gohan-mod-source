#nullable enable
using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Entities.Ascension;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Rooms;

namespace GohanMod.GohanCode.Monsters.Act4;

public abstract class ActFourBossEncounter(string artName) : CustomEncounterModel(RoomType.Monster)
{
    public override string BossNodePath => $"res://Gohan/Images/Map/{artName}_icon";
    public override int MinGoldReward => AscensionHelper.GetValueIfAscension(AscensionLevel.Poverty, GohanBalance.ActFourBossGoldAscension, GohanBalance.ActFourBossGold);
    public override int MaxGoldReward => MinGoldReward;
    public override bool IsValidForAct(ActModel act) => false;

#pragma warning disable CS0672
    public override string CustomScenePath => $"res://Gohan/Scenes/Encounters/{artName}_boss.tscn";
#pragma warning restore CS0672
    public override BackgroundAssets CustomEncounterBackground(ActModel parentAct, Rng rng) => new($"gohan_{artName}", rng);
}

public sealed class BuuBossEncounter() : ActFourBossEncounter("buu")
{
    public override IReadOnlyList<string> Slots => ["buu"];
    public override IEnumerable<MonsterModel> AllPossibleMonsters => [ModelDb.Monster<MajinBuu>()];

    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters() =>
        [(ModelDb.Monster<MajinBuu>().ToMutable(), "buu")];
}

public sealed class CellMaxBossEncounter() : ActFourBossEncounter("cellmax")
{
    public override IReadOnlyList<string> Slots => ["cellmax"];
    public override IEnumerable<MonsterModel> AllPossibleMonsters => [ModelDb.Monster<CellMax>()];

    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters() =>
        [(ModelDb.Monster<CellMax>().ToMutable(), "cellmax")];
}
