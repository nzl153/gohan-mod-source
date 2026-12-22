using BaseLib.Config;
using BaseLib.Config.UI;
using Godot;
using GohanMod.GohanCode.Presentation;
using GohanMod.GohanCode.Trial;
using HarmonyLib;
using MegaCrit.Sts2.Core.ControllerInput;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.HoverTips;

namespace GohanMod.GohanCode.Config;

/// <summary>
/// 悟饭 mod 设置。BaseLib 按 static 属性的声明顺序生成界面，标签和悬停说明在 settings_ui.json。
/// 内容开关只在单人生效：联机各端独立生成地图和事件池，配置不一致会分叉。
/// </summary>
[ConfigHoverTipsByDefault]
public sealed class GohanModConfig : SimpleModConfig
{
    /// <summary>比克的试炼档位，开局读一次；只给单人悟饭。</summary>
    [ConfigSection("TrialSection")]
    public static GohanTrialLevel PiccoloTrial { get; set; }

    [ConfigSection("BossRushSection")]
    public static bool DisableBossRush { get; set; }

    [ConfigVisibleIf(nameof(DisableBossRush), Invert = true)]
    public static bool AllowBossRushForAll { get; set; }

    [ConfigSection("ElitesSection")]
    public static bool DisableDragonBallElites { get; set; }

    [ConfigVisibleIf(nameof(DisableDragonBallElites), Invert = true)]
    public static bool DisableSaibamenElite { get; set; }

    [ConfigVisibleIf(nameof(DisableDragonBallElites), Invert = true)]
    public static bool DisableCellJrElite { get; set; }

    [ConfigVisibleIf(nameof(DisableDragonBallElites), Invert = true)]
    public static bool DisableDaburaElite { get; set; }

    [ConfigVisibleIf(nameof(DisableDragonBallElites), Invert = true)]
    public static bool AllowSaibamenForAll { get; set; }

    [ConfigSection("EventsSection")]
    public static bool DisableModEvents { get; set; }

    /// <summary>纯表现，各端自己看自己的，联机也生效。</summary>
    [ConfigSection("PresentationSection")]
    public static bool DisableEnemyLines { get; set; }

    [ConfigHideInUI]
    public static bool HideMissingKakarotNotice { get; set; }

    public override void SetupConfigUI(Control optionContainer)
    {
        base.SetupConfigUI(optionContainer);
        foreach (var row in optionContainer.FindChildren("*", "", true, false).OfType<NConfigOptionRow>())
        {
            var control = row.SettingControl;
            GohanControllerUi.AddFocusGlyph(control, MegaInput.select, Control.LayoutPreset.CenterLeft,
                new Vector2(-34f, -14f), 28f);
            var shownFromFocus = false;
            control.FocusEntered += () =>
            {
                if (NControllerManager.Instance.IsUsingDirectionalNavigation)
                {
                    shownFromFocus = true;
                    ShowOptionTip(row);
                }
            };
            control.FocusExited += () =>
            {
                if (shownFromFocus)
                {
                    shownFromFocus = false;
                    NHoverTipSet.Remove(row);
                }
            };
        }
    }

    private static readonly Action<NConfigOptionRow> ShowOptionTip = AccessTools.MethodDelegate<Action<NConfigOptionRow>>(
        AccessTools.Method(typeof(NConfigOptionRow), "OnHovered"));
}
