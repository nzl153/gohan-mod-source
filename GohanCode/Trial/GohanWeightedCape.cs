using GohanMod.GohanCode.Growth;
using GohanMod.GohanCode.Monsters.Act4;
using GohanMod.GohanCode.Potential;
using GohanMod.GohanCode.Relics;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Entities.RestSite;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Monsters;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.ValueProps;

namespace GohanMod.GohanCode.Trial;

/// <summary>
/// 比克的试炼（悟饭专属难度，单人）。开局按设置档位给这件遗物，敌人生命 / 伤害加成和三档奖励都挂在它身上：
/// 一档每场战斗第一次失去生命 +1 潜力；二档精英和 Boss 战后学习 / 锻炼翻倍，可脱下披风潜力 +3（脱了本场不翻倍）；
/// 三档篝火多两个和比克对练的选项。
/// </summary>
public sealed class GohanWeightedCape : GohanRelic
{
    private int _level = 1;

    public override RelicRarity Rarity => RelicRarity.Event;
    public override bool IsAllowedInShops => false;
    protected override string ArtName => "weighted_cape";

#if STS2_V113
    protected override bool IsAllowedInternal(IRunState runState) => false;
#else
    public override bool IsAllowed(IRunState runState) => false;
#endif

    [SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
    private int SavedLevel
    {
        get => _level;
        set
        {
            AssertMutable();
            _level = value;
            DynamicVars["Tier"].BaseValue = value;
            DynamicVars["HpBoost"].BaseValue = HpBoost;
            DynamicVars["DamageBoost"].BaseValue = DamageBoost;
            DynamicVars["SigHp"].BaseValue = SignatureHpBoost;
            DynamicVars["SigDmg"].BaseValue = SignatureDamageBoost;
            DynamicVars["GrowthUnlocked"].BaseValue = value >= 2 ? 1 : 0;
            DynamicVars["RestUnlocked"].BaseValue = value >= 3 ? 1 : 0;
        }
    }

    [SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
    private bool CapeRemoved { get; set; }

    [SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
    private bool HpLossRewarded { get; set; }

    [SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
    private bool DoubleGrowthPending { get; set; }

    public bool RequestPending { get; set; }

    public int Level => SavedLevel;
    public bool CapeRemovedThisCombat => CapeRemoved;

    public void SetLevel(int level) => SavedLevel = level;

    internal static (int Hp, int Damage) EnemyBoosts(GohanTrialLevel level) => level switch
    {
        GohanTrialLevel.Wilderness => (25, 10),
        GohanTrialLevel.WeightedCape => (50, 20),
        GohanTrialLevel.SpecialBeamCannon => (60, 25),
        _ => (0, 0),
    };

    public int HpBoost => EnemyBoosts((GohanTrialLevel)Level).Hp;
    public int DamageBoost => EnemyBoosts((GohanTrialLevel)Level).Damage;

    // 悟饭 mod 的精英、Boss 和弗利萨：一档、二档 +10% 生命和伤害，三档 +20% 生命、+15% 伤害（同卡卡罗特重力）。
    private int SignatureHpBoost => Level == 3 ? 20 : 10;
    private int SignatureDamageBoost => Level == 3 ? 15 : 10;
    public int HpBoostIn(EncounterModel encounter) => IsSignatureFight(encounter) ? SignatureHpBoost : HpBoost;
    private int DamageBoostIn(EncounterModel encounter) => IsSignatureFight(encounter) ? SignatureDamageBoost : DamageBoost;

    private static bool IsSignatureFight(EncounterModel encounter) =>
        encounter?.Id.Entry is { } id
        && (id.StartsWith("GOHANMOD-", StringComparison.Ordinal) || id == "KAKAROTMOD-FRIEZA_BOSS_ENCOUNTER");

    public bool IsActive => Level is >= 1 and <= 3
        && Owner.RunState.Players.Count == 1
        && GohanGrowth.IsGohan(Owner)
        && !RunManager.Instance.NetService.Type.IsMultiplayer();

    private bool IsTrialCombat => IsActive && Owner.Creature.CombatState != null;

    public bool CanTakeOffCape => IsTrialCombat && Level >= 2 && !CapeRemoved && Owner.Creature.IsAlive;

    /// <summary>脱下披风：潜力固定 +3。</summary>
    public const int CapePotential = 3;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("Tier", 1),
        new DynamicVar("HpBoost", 25),
        new DynamicVar("DamageBoost", 10),
        new DynamicVar("SigHp", 10),
        new DynamicVar("SigDmg", 10),
        new DynamicVar("GrowthUnlocked", 0),
        new DynamicVar("RestUnlocked", 0),
    ];

    /// <summary>战后学习 / 锻炼是否翻倍；读一次就清掉。</summary>
    public static bool ConsumeDoubleGrowth(Player player)
    {
        var relic = player?.GetRelic<GohanWeightedCape>();
        if (relic is not { DoubleGrowthPending: true })
        {
            return false;
        }

        relic.DoubleGrowthPending = false;
        return true;
    }

    public static bool HasDoubleGrowth(Player player) => player?.GetRelic<GohanWeightedCape>() is { DoubleGrowthPending: true };

    public override Task BeforeCombatStart()
    {
        CapeRemoved = false;
        HpLossRewarded = false;
        DoubleGrowthPending = false;
        RequestPending = false;
        return Task.CompletedTask;
    }

    public override async Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result,
        ValueProp props, Creature dealer, CardModel cardSource)
    {
        if (!IsTrialCombat || HpLossRewarded || target != Owner.Creature || result.UnblockedDamage <= 0
            || !target.IsAlive || !CombatManager.Instance.IsInProgress)
        {
            return;
        }

        HpLossRewarded = true;
        Flash();
        await PotentialPower.AddAsync(choiceContext, target, 1, null);
    }

    public override Task AfterCombatVictory(CombatRoom room)
    {
        if (IsActive && Level >= 2 && !CapeRemoved && (room.RoomType is RoomType.Elite or RoomType.Boss || room.Encounter is ActFourBossEncounter))
        {
            DoubleGrowthPending = true;
            Flash();
        }

        return Task.CompletedTask;
    }

    public override Task AfterCombatEnd(CombatRoom room)
    {
        RequestPending = false;
        return Task.CompletedTask;
    }

    public override decimal ModifyDamageMultiplicative(Creature target, decimal amount, ValueProp props,
        Creature dealer, CardModel cardSource, CardPlay cardPlay)
    {
        return IsTrialCombat && dealer is { Side: CombatSide.Enemy, Monster: not null } && props.IsPoweredAttack()
            ? 1m + DamageBoostIn(Owner.Creature.CombatState.Encounter) / 100m
            : 1m;
    }

    public override bool TryModifyPowerAmountReceived(PowerModel canonicalPower, Creature target, decimal amount,
        Creature applier, out decimal modifiedAmount)
    {
        modifiedAmount = amount;
        if (canonicalPower is not (HardenedShellPower or PlowPower) || Level < 2 || !IsTrialCombat
            || target.Side != CombatSide.Enemy || amount <= 0)
        {
            return false;
        }

        // 珊瑚按档位限伤，仪式兽按生命倍率放大原进阶的击晕线。
        modifiedAmount = canonicalPower switch
        {
            HardenedShellPower when target.Monster is SkulkingColony => Level == 3 ? 40m : 30m,
            PlowPower when target.Monster is CeremonialBeast => Math.Floor(amount * (1m + HpBoost / 100m)),
            _ => amount,
        };
        return modifiedAmount != amount;
    }

    public override bool TryModifyRestSiteOptions(Player player, ICollection<RestSiteOption> options)
    {
        if (player != Owner || !IsActive || Level < 3)
        {
            return false;
        }

        options.Add(new GohanTrialSparRestSiteOption(player, true));
        options.Add(new GohanTrialSparRestSiteOption(player, false));
        return true;
    }

    public void MarkCapeRemoved()
    {
        AssertMutable();
        CapeRemoved = true;
        RequestPending = false;
        Flash();
    }
}
