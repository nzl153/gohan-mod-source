#nullable enable
using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Acts;
using MegaCrit.Sts2.Core.Rooms;

namespace GohanMod.GohanCode.Monsters;

public sealed class DaburaElite() : CustomEncounterModel(RoomType.Elite)
{
#pragma warning disable CS0672
    public override string CustomScenePath => "res://Gohan/Scenes/Encounters/dabura_elite.tscn";
#pragma warning restore CS0672
    public override IReadOnlyList<string> Slots => ["dabura"];
    public override IEnumerable<MonsterModel> AllPossibleMonsters => [ModelDb.Monster<Dabura>()];

    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters() =>
        [(ModelDb.Monster<Dabura>().ToMutable(), Slots[0])];

    public override bool IsValidForAct(ActModel act) => act is Glory;
}

public sealed class CellJrElite() : CustomEncounterModel(RoomType.Elite)
{
    internal const string BlastOpeningSlot = "second";
    private static readonly string[] SlotNames = ["first", BlastOpeningSlot, "third"];

#pragma warning disable CS0672
    public override string CustomScenePath => "res://Gohan/Scenes/Encounters/cell_jr_elite.tscn";
#pragma warning restore CS0672
    public override IReadOnlyList<string> Slots => SlotNames;
    public override IEnumerable<MonsterModel> AllPossibleMonsters => [ModelDb.Monster<CellJr>()];

    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters() =>
    [
        (ModelDb.Monster<CellJr>().ToMutable(), SlotNames[0]),
        (ModelDb.Monster<CellJr>().ToMutable(), SlotNames[1]),
        (ModelDb.Monster<CellJr>().ToMutable(), SlotNames[2]),
    ];

    public override bool IsValidForAct(ActModel act) => act is Hive;
}
