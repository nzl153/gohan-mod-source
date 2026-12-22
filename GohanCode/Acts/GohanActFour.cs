#nullable enable
using BaseLib.Abstracts;
using GohanMod.GohanCode.Monsters.Act4;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Acts;
using MegaCrit.Sts2.Core.Models.Encounters;
using MegaCrit.Sts2.Core.Runs;

namespace GohanMod.GohanCode.Acts;

public sealed class GohanActFour() : CustomActModel(4, autoAdd: false)
{
    internal const int ActIndex = 3;
    internal const string FriezaIconPath = "res://Gohan/Images/Map/frieza_icon";

    internal static EncounterModel? FriezaEncounter => ModelDb.GetByIdOrNull<EncounterModel>(
        new ModelId(ModelId.SlugifyCategory<EncounterModel>(), "KAKAROTMOD-FRIEZA_BOSS_ENCOUNTER"));

    internal static ActFourBossEncounter? GetIntermediateBoss(ActModel act, MapPoint? point)
    {
        if (act is not GohanActFour || point is not { PointType: MapPointType.Monster } || point.coord.col != StraightMap.Center)
        {
            return null;
        }

        return point.coord.row switch
        {
            // 旧存档保留多一个火堆的地图。两版路线只有这两场普通战斗节点。
            2 or 3 => ModelDb.Encounter<BuuBossEncounter>(),
            5 or 6 => ModelDb.Encounter<CellMaxBossEncounter>(),
            _ => null,
        };
    }

    private static Glory PlaceholderAct => ModelDb.Act<Glory>();

    protected override string CustomBackgroundScenePath => PlaceholderAct.BackgroundScenePath;
    protected override string CustomMapTopBgPath => PlaceholderAct.MapTopBgPath;
    protected override string CustomMapMidBgPath => PlaceholderAct.MapMidBgPath;
    protected override string CustomMapBotBgPath => PlaceholderAct.MapBotBgPath;
    protected override string CustomRestSiteBackgroundPath => PlaceholderAct.RestSiteBackgroundPath;

    public override IEnumerable<AncientEventModel> AllAncients => [];
    public override IEnumerable<EventModel> AllEvents => [];
    public override IEnumerable<EncounterModel> GenerateAllEncounters()
    {
        // 读档时若卡卡罗特已卸载，原版会从这里另挑一个 Boss 顶替，至少要留两个不同的
        yield return FriezaEncounter ?? ModelDb.Encounter<QueenBoss>();
        yield return ModelDb.Encounter<TestSubjectBoss>();
    }
    protected override int NumberOfWeakEncounters => 0;
    protected override int BaseNumberOfRooms => 2;

    protected override ActMap CustomCreateMap(RunState runState, bool replaceTreasureWithElites) =>
        new StraightMap(runState.Act.HasSecondBoss);

    private sealed class StraightMap : ActMap
    {
        private const int MapWidth = 7;
        internal const int Center = MapWidth / 2;

        public override MapPoint StartingMapPoint { get; } = new(Center, 0) { PointType = MapPointType.RestSite, CanBeModified = false };
        public override MapPoint BossMapPoint { get; }
        public override MapPoint? SecondBossMapPoint { get; }
        protected override MapPoint?[,] Grid { get; }

        public StraightMap(bool hasSecondBoss)
        {
            // 旧框架存档仍可能带第二个原生 Boss。
            MapPointType[] route = hasSecondBoss
                ? [MapPointType.RestSite, MapPointType.Shop]
                : [
                    MapPointType.Shop, MapPointType.Monster,
                    MapPointType.RestSite, MapPointType.Shop, MapPointType.Monster,
                    MapPointType.RestSite, MapPointType.Shop,
                ];
            int bossRow = route.Length + 1;
            Grid = new MapPoint?[MapWidth, bossRow];
            BossMapPoint = new(Center, bossRow) { PointType = MapPointType.Boss, CanBeModified = false };
            var previous = StartingMapPoint;
            for (int i = 0; i < route.Length; i++)
            {
                var point = new MapPoint(Center, i + 1) { PointType = route[i], CanBeModified = false };
                Grid[Center, i + 1] = point;
                previous.AddChildPoint(point);
                previous = point;
            }
            startMapPoints.Add(Grid[Center, 1]!);
            previous.AddChildPoint(BossMapPoint);
            if (hasSecondBoss)
            {
                SecondBossMapPoint = new(Center, bossRow + 1) { PointType = MapPointType.Boss, CanBeModified = false };
                BossMapPoint.AddChildPoint(SecondBossMapPoint);
            }
        }
    }
}
