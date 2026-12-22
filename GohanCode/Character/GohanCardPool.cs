using BaseLib.Abstracts;
using Godot;

namespace GohanMod.GohanCode.Character;

public class GohanCardPool : CustomCardPoolModel
{
    public override string Title => Gohan.CharacterId;

    // 保留 CustomCardPoolModel 默认的 EnergyColorName（带 '∴' 分隔符），
    // BaseLib 的 CustomEnergyIconPatches 才能自动接管牌面与行内能量图标。
    public override string BigEnergyIconPath => GohanAssets.EnergyIconBig;
    public override string TextEnergyIconPath => GohanAssets.EnergyIcon;

    // 比克道服紫：比奥萝拉的粉紫（0.77/0.55）更偏蓝、更深。
    public override float H => 0.73f;
    public override float S => 0.66f;
    public override float V => 0.80f;

    public override Color DeckEntryCardColor => Gohan.ThemeColor;
    public override Color EnergyOutlineColor => new("2E1650");
    public override bool IsColorless => false;
}
