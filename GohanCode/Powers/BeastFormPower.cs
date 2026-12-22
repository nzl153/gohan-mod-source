using BaseLib.Abstracts;
using GohanMod.GohanCode.Forms;
using GohanMod.GohanCode.Potential;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;

namespace GohanMod.GohanCode.Powers;

/// <summary>野兽形态记录自身施加的力敏，移除时只收回这一部分。</summary>
public sealed class BeastFormPower : CustomPowerModel
{
    private const string StrengthKey = "Strength";
    private const string DexterityKey = "Dexterity";
    private const string EnergyKey = "Energy";
    private const string DrawKey = "Draw";

    private int _appliedStrength;
    private int _appliedDexterity;

    public override PowerInstanceType InstanceType => PowerInstanceType.None;
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;

    public override string CustomPackedIconPath =>
        GohanAssets.PowerIconOrFallback("beast_form", ModelDb.Power<VigorPower>().PackedIconPath);

    public override string CustomBigIconPath =>
        GohanAssets.PowerBigIconOrFallback("beast_form", ModelDb.Power<VigorPower>().ResolvedBigIconPath);

    public override MegaCrit.Sts2.Core.Localization.LocString Description
    {
        get
        {
            var loc = base.Description;
            loc.Add(StrengthKey, GohanBalance.BeastStrength);
            loc.Add(DexterityKey, GohanBalance.BeastDexterity);
            loc.Add(EnergyKey, GohanBalance.BeastMaxEnergyBonus);
            loc.Add(DrawKey, GohanBalance.BeastExtraDrawPerTurn);
            return loc;
        }
    }

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar(StrengthKey, GohanBalance.BeastStrength),
        new DynamicVar(DexterityKey, GohanBalance.BeastDexterity),
        new DynamicVar(EnergyKey, GohanBalance.BeastMaxEnergyBonus),
        new DynamicVar(DrawKey, GohanBalance.BeastExtraDrawPerTurn),
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromPower<StrengthPower>(),
        HoverTipFactory.FromPower<DexterityPower>(),
    ];

    public override async Task BeforeApplied(Creature target, decimal amount, Creature applier, CardModel cardSource)
    {
        var ctx = new ThrowingPlayerChoiceContext();
        _appliedStrength = await GohanFormStats.ApplyOwnedBonusAsync<StrengthPower>(
            ctx,
            target,
            GohanBalance.BeastStrength,
            cardSource);
        _appliedDexterity = await GohanFormStats.ApplyOwnedBonusAsync<DexterityPower>(
            ctx,
            target,
            GohanBalance.BeastDexterity,
            cardSource);
    }

    // 变身时烧牌换来的力敏也算形态加成，离开野兽形态时一起回收。
    public async Task AddBurnBonusAsync(PlayerChoiceContext ctx, int strength, int dexterity, CardModel cardSource)
    {
        _appliedStrength += await GohanFormStats.ApplyOwnedBonusAsync<StrengthPower>(ctx, Owner, strength, cardSource);
        if (Owner.IsAlive && CombatManager.Instance.IsInProgress)
        {
            _appliedDexterity += await GohanFormStats.ApplyOwnedBonusAsync<DexterityPower>(ctx, Owner, dexterity, cardSource);
        }
    }

    public override async Task AfterApplied(Creature applier, CardModel cardSource)
    {
        var ctx = new ThrowingPlayerChoiceContext();
        if (Owner.GetPower<PotentialTrackerPower>() is { } tracker)
        {
            await tracker.SyncAwakeningBonusAsync(ctx);
        }

        // 即便通过控制台直接施加野兽形态，也自动脱掉赛亚超人装并收回 +1/+1。
        if (Owner.IsAlive && Owner.HasPower<SaiyamanSuitPower>())
        {
            await PowerCmd.Remove<SaiyamanSuitPower>(Owner);
        }
    }

    public override decimal ModifyMaxEnergy(Player player, decimal amount)
    {
        if (player != Owner.Player)
        {
            return amount;
        }

        return amount + GohanBalance.BeastMaxEnergyBonus;
    }

    public override decimal ModifyHandDraw(Player player, decimal count)
    {
        if (player != Owner.Player)
        {
            return count;
        }

        return count + GohanBalance.BeastExtraDrawPerTurn;
    }

    public override async Task AfterRemoved(Creature oldOwner)
    {
        var str = _appliedStrength;
        var dex = _appliedDexterity;
        _appliedStrength = 0;
        _appliedDexterity = 0;

        await GohanFormStats.RollbackOwnedBonusAsync<StrengthPower>(oldOwner, str);
        await GohanFormStats.RollbackOwnedBonusAsync<DexterityPower>(oldOwner, dex);

        if (oldOwner.IsAlive && CombatManager.Instance.IsInProgress)
        {
            if (oldOwner.GetPower<PotentialTrackerPower>() is { } tracker)
            {
                await tracker.SyncAwakeningBonusAsync(new ThrowingPlayerChoiceContext());
            }
        }
    }
}
