using BaseLib.Abstracts;
using Godot;

namespace GohanMod.GohanCode.Character;

public class GohanRelicPool : CustomRelicPoolModel
{
    public override string BigEnergyIconPath => GohanAssets.EnergyIconBig;
    public override string TextEnergyIconPath => GohanAssets.EnergyIcon;
    public override Color LabOutlineColor => Gohan.ThemeColor;
}
