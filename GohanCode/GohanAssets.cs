using Godot;

namespace GohanMod.GohanCode;

/// <summary>
/// 孙悟饭资源路径集中定义。正式美术替换时只改文件名或覆盖同名文件。
/// </summary>
public static class GohanAssets
{
    public const string CombatVisualScene = "res://Gohan/Scenes/GohanVisual.tscn";
    public const string CharSelectBgScene = "res://Gohan/Scenes/CharSelect/GohanCharSelectBg.tscn";
    public const string EnergyCounterScene = "res://Gohan/Scenes/Combat/gohan_energy_counter.tscn";
    public const string CardTrailScene = "res://Gohan/Scenes/Vfx/gohan_card_trail.tscn";
    public const string CharSelectTransition = "res://Gohan/Materials/Transitions/gohan_transition_mat.tres";

    public const string NamekStand = "res://Gohan/Images/Charui/gohan_namek_stand.png";
    public const string GotenStand = "res://Gohan/Images/Combat/goten/stand.png";
    public const string GotenSuperSaiyanStand = "res://Gohan/Images/Combat/goten/ss_stand.png";
    public const string CharSelectIcon = "res://Gohan/Images/Charui/char_select_gohan.png";
    public const string CharSelectLockedIcon = "res://Gohan/Images/Charui/char_select_gohan_locked.png";
    public const string CharacterIcon = "res://Gohan/Images/Charui/character_icon_gohan.png";
    public const string CharacterIconOutline = "res://Gohan/Images/Charui/character_icon_gohan_outline.png";
    public const string MapMarker = "res://Gohan/Images/Charui/map_marker_gohan.png";
    public const string EnergyIcon = "res://Gohan/Images/Charui/gohan_energy_icon.png";
    public const string EnergyIconBig = "res://Gohan/Images/Charui/gohan_energy_icon_big.png";

    public const string HandPoint = "res://Gohan/Images/Charui/gohan_hand_point.png";
    public const string HandRock = "res://Gohan/Images/Charui/gohan_hand_rock.png";
    public const string HandPaper = "res://Gohan/Images/Charui/gohan_hand_paper.png";
    public const string HandScissors = "res://Gohan/Images/Charui/gohan_hand_scissors.png";

    public const string RewardStudyIcon = "res://Gohan/Images/UI/gohan_reward_study.webp";
    public const string RewardTrainIcon = "res://Gohan/Images/UI/gohan_reward_train.webp";
    public const string TimeMachineEventPortrait = "res://Gohan/Images/Events/gohan_time_machine.png";

    public static string CardPortrait(string name) => $"res://Gohan/Images/Cards/{name}.png";
    public static string EventPortrait(string name) => $"res://Gohan/Images/Events/{name}.png";
    public static string PotionIcon(string name) => $"res://Gohan/Images/Potions/{name}.png";
    public static string RelicIcon(string name) => $"res://Gohan/Images/Relics/{name}.png";
    public static string RelicOutlineIcon(string name) => $"res://Gohan/Images/Relics/{name}_outline.png";
    public static string RelicBigIcon(string name) => $"res://Gohan/Images/Relics/Big/{name}.png";
    public static string PowerIcon(string name) => $"res://Gohan/Images/Powers/{name}.png";
    public static string PowerBigIcon(string name) => $"res://Gohan/Images/Powers/Big/{name}.png";

    public static string PowerIconOrFallback(string name, string fallbackPath)
    {
        var path = PowerIcon(name);
        return ResourceLoader.Exists(path) ? path : fallbackPath;
    }

    public static string PowerBigIconOrFallback(string name, string fallbackPath)
    {
        var path = PowerBigIcon(name);
        return ResourceLoader.Exists(path) ? path : fallbackPath;
    }
}
