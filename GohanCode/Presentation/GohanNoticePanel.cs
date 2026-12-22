using Godot;
using MegaCrit.Sts2.Core.ControllerInput;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.Screens.ScreenContext;

namespace GohanMod.GohanCode.Presentation;

/// <summary>居中的提示卡片：暗幕 + 深色卡片 + 金色细线，两个按钮。字体和台词字幕同一套。</summary>
public sealed partial class GohanNoticePanel : CanvasLayer, IScreenContext
{
    private static readonly Color Gold = new(1f, 0.78f, 0.38f);
    private static readonly Color Paper = new(0.97f, 0.94f, 0.88f);
    private static readonly Color Card = new(0.07f, 0.055f, 0.06f, 0.96f);

    public Control DefaultFocusedControl { get; private set; }

    public override void _Ready() => DefaultFocusedControl.GrabFocus();

    public static void Show(Node host, string title, string body, string close, string hide, string lang, Action onHide)
    {
        var (titleFont, bodyFont) = GohanLineCaption.Fonts(lang, host.GetTree().Root);
        var modal = NModalContainer.Instance;
        var layer = new GohanNoticePanel { Name = "GohanNotice", Layer = 120 };

        var root = new Control { Modulate = Colors.Transparent };
        root.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        layer.AddChild(root);
        var dim = new ColorRect { Color = new Color(0f, 0f, 0f, 0.55f) };
        dim.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        root.AddChild(dim);

        var center = new CenterContainer();
        center.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        root.AddChild(center);
        var card = new PanelContainer { CustomMinimumSize = new Vector2(640f, 0f) };
        card.AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = Card,
            BorderColor = Gold with { A = 0.55f },
            BorderWidthTop = 2, BorderWidthBottom = 2,
            CornerRadiusTopLeft = 6, CornerRadiusTopRight = 6, CornerRadiusBottomLeft = 6, CornerRadiusBottomRight = 6,
            ContentMarginLeft = 48, ContentMarginRight = 48, ContentMarginTop = 36, ContentMarginBottom = 32,
            ShadowColor = new Color(0f, 0f, 0f, 0.5f), ShadowSize = 24,
        });
        center.AddChild(card);

        var col = new VBoxContainer();
        col.AddThemeConstantOverride("separation", 18);
        card.AddChild(col);
        col.AddChild(Text(title, titleFont, 34, Gold.Lerp(Paper, 0.2f), HorizontalAlignment.Center));
        col.AddChild(new ColorRect { Color = Gold with { A = 0.35f }, CustomMinimumSize = new Vector2(0f, 1f) });
        var words = Text(body, bodyFont, 24, Paper, HorizontalAlignment.Left);
        words.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        words.CustomMinimumSize = new Vector2(544f, 0f);
        col.AddChild(words);

        var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        row.AddThemeConstantOverride("separation", 20);
        col.AddChild(new Control { CustomMinimumSize = new Vector2(0f, 4f) });
        col.AddChild(row);

        var closing = false;
        void Close(bool remember = false)
        {
            if (closing)
            {
                return;
            }

            closing = true;
            if (remember)
            {
                onHide();
            }

            var tw = root.CreateTween();
            tw.TweenProperty(root, "modulate:a", 0f, 0.18f);
            tw.TweenCallback(Callable.From(() =>
            {
                if (modal.OpenModal == layer)
                {
                    modal.Clear();
                }
            }));
        }

        var hideButton = Button(hide, titleFont, false);
        hideButton.Pressed += () => Close(remember: true);
        var closeButton = Button(close, titleFont, true);
        closeButton.Pressed += () => Close();
        row.AddChild(hideButton);
        row.AddChild(closeButton);

        // 手柄/键盘焦点只在两个按钮间切换，不漏到下面的主菜单；Esc 等同关闭。
        foreach (var button in new[] { hideButton, closeButton })
        {
            var other = button == hideButton ? closeButton : hideButton;
            button.FocusNeighborLeft = button.FocusNeighborRight = button.GetPathTo(other);
            button.FocusNeighborTop = button.FocusNeighborBottom = button.GetPathTo(button);
            button.FocusNext = button.FocusPrevious = button.GetPathTo(other);
            GohanControllerUi.BindSelect(button);
            GohanControllerUi.AddFocusGlyph(button, MegaInput.select, Control.LayoutPreset.CenterBottom,
                new Vector2(-14f, 4f), 28f);
            button.GuiInput += e =>
            {
                if ((e is InputEventKey && e.IsActionPressed(MegaInput.cancel))
                    || (e is InputEventAction && e.IsActionReleased(MegaInput.cancel)))
                {
                    button.AcceptEvent();
                    Close();
                }
            };
        }

        layer.DefaultFocusedControl = closeButton;
        layer.Ready += () => root.CreateTween().TweenProperty(root, "modulate", Colors.White, 0.25f);
        modal.Add(layer, showBackstop: false);
    }

    private static Label Text(string text, Font font, int size, Color color, HorizontalAlignment align)
    {
        var label = new Label { Text = text, HorizontalAlignment = align };
        if (font != null)
        {
            label.AddThemeFontOverride("font", font);
        }

        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_color", color);
        label.AddThemeConstantOverride("line_spacing", 6);
        return label;
    }

    private static Button Button(string text, Font font, bool primary)
    {
        var button = new Button { Text = text, CustomMinimumSize = new Vector2(220f, 52f), FocusMode = Control.FocusModeEnum.All };
        if (font != null)
        {
            button.AddThemeFontOverride("font", font);
        }

        button.AddThemeFontSizeOverride("font_size", 21);
        var fill = primary ? Gold with { A = 0.9f } : new Color(1f, 1f, 1f, 0.06f);
        var text0 = primary ? new Color(0.12f, 0.08f, 0.04f) : Paper;
        foreach (var (state, bg) in new[] { ("normal", fill), ("hover", fill.Lightened(0.15f)), ("pressed", fill.Darkened(0.15f)), ("focus", fill.Lightened(0.08f)) })
        {
            button.AddThemeStyleboxOverride(state, new StyleBoxFlat
            {
                BgColor = bg,
                BorderColor = Gold with { A = primary ? 1f : 0.5f },
                BorderWidthLeft = 1, BorderWidthRight = 1, BorderWidthTop = 1, BorderWidthBottom = 1,
                CornerRadiusTopLeft = 4, CornerRadiusTopRight = 4, CornerRadiusBottomLeft = 4, CornerRadiusBottomRight = 4,
            });
        }

        foreach (var key in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_focus_color" })
        {
            button.AddThemeColorOverride(key, text0);
        }

        return button;
    }
}
