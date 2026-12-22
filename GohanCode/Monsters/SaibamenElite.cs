using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Acts;
using MegaCrit.Sts2.Core.Rooms;

namespace GohanMod.GohanCode.Monsters;

/// <summary>精英「栽培人」：第一幕，三只。只有队里有悟饭或卡卡罗特时才进精英池（见 SaibamenElitePoolPatch）。</summary>
public sealed class SaibamenElite : CustomEncounterModel
{
    private static readonly string[] SlotNames = ["first", "second", "third"];

    public SaibamenElite() : base(RoomType.Elite)
    {
    }

#pragma warning disable CS0672 // BaseLib 3.4.8 标了过时，旧写法两个分支都还能用
    public override string CustomScenePath => "res://Gohan/Scenes/Encounters/saibamen_elite.tscn";
#pragma warning restore CS0672
    public override IReadOnlyList<string> Slots => SlotNames;

    public override IEnumerable<MonsterModel> AllPossibleMonsters => [ModelDb.Monster<Saibaman>()];

    protected override IReadOnlyList<(MonsterModel, string)> GenerateMonsters() =>
    [
        (ModelDb.Monster<Saibaman>().ToMutable(), "first"),
        (ModelDb.Monster<Saibaman>().ToMutable(), "second"),
        (ModelDb.Monster<Saibaman>().ToMutable(), "third"),
    ];

    public override bool IsValidForAct(ActModel act) => act is Overgrowth or Underdocks;
}
