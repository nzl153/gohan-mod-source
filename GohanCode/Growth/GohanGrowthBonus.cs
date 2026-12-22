namespace GohanMod.GohanCode.Growth;

/// <summary>
/// 战后学习 / 锻炼附带的随机临时收益，只作用于下一场战斗。整数值直接写入存档，禁止重排。
/// </summary>
public enum GohanGrowthBonus
{
    None = 0,

    // 学习
    Prep = 1,
    Reading = 2,
    Insight = 3,
    Solve = 4,

    // 锻炼
    Strength = 5,
    Reflex = 6,
    Sparring = 7,
    Potential = 8,
}

public static class GohanGrowthBonusText
{
    /// <summary>gameplay_ui 里的键前缀，后接 _TITLE / _DESC。</summary>
    public static string LocKey(this GohanGrowthBonus bonus) =>
        $"GOHANMOD-GOHAN_BONUS_{bonus.ToString().ToUpperInvariant()}";

    /// <summary>_DESC 文案里 {0} {1} {2} 对应的数值。</summary>
    public static object[] DescArgs(this GohanGrowthBonus bonus) => bonus switch
    {
        GohanGrowthBonus.Prep => [GohanBalance.GrowthBonusPrepEnergy],
        GohanGrowthBonus.Reading => [GohanBalance.GrowthBonusReadingDraw],
        GohanGrowthBonus.Insight => [GohanBalance.GrowthBonusInsightEnergy, GohanBalance.GrowthBonusInsightDraw],
        GohanGrowthBonus.Solve =>
            [GohanBalance.GrowthBonusSolveMinCost, GohanBalance.GrowthBonusSolveCostReduction, GohanBalance.GrowthBonusSolveDraw],
        GohanGrowthBonus.Strength => [GohanBalance.GrowthBonusStrength],
        GohanGrowthBonus.Reflex => [GohanBalance.GrowthBonusDexterity],
        GohanGrowthBonus.Sparring => [GohanBalance.GrowthBonusBlock],
        GohanGrowthBonus.Potential => [GohanBalance.GrowthBonusPotential],
        _ => [],
    };
}
