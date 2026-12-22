namespace GohanMod.GohanCode.Potential;

/// <summary>
/// 悟饭双态：懦弱（潜力未达觉醒门槛）与觉醒（潜力 ≥ 觉醒门槛）。
/// 由当前潜力层数实时计算，不另存独立布尔状态。
/// </summary>
public enum GohanStance
{
    Timid,
    Awakened,
}
