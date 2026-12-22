using Godot;
using GohanMod.GohanCode.Growth;
using MegaCrit.Sts2.Core.Localization;

namespace GohanMod.GohanCode.Presentation;

/// <summary>长大或换路线时在屏幕上方横过一条字幕，带新形态的小立绘。</summary>
public static class GohanGrowthCaption
{
    private static readonly Color Gold = new(1f, 0.82f, 0.36f);
    private static readonly Color Cream = new(0.98f, 0.94f, 0.86f);
    private static readonly Color Ink = new(0.08f, 0.05f, 0.03f);

    public static void Show(GohanAge age, GohanRoute route, bool grewUp)
    {
        if (Engine.GetMainLoop() is not SceneTree tree)
        {
            return;
        }

        var form = age switch
        {
            GohanAge.Namek => "NAMEK",
            GohanAge.Cell => "CELL",
            _ => route switch
            {
                GohanRoute.Scholar => "SCHOLAR",
                GohanRoute.Fighter => "FIGHTER",
                _ => "HIGHSCHOOL",
            },
        };
        var title = Loc(grewUp ? "GOHANMOD-GOHAN_GROWUP_TITLE" : "GOHANMOD-GOHAN_ROUTE_CHANGE_TITLE");
        var name = Loc("GOHANMOD-GOHAN_FORM_" + form);
        var sub = grewUp ? Loc("GOHANMOD-GOHAN_GROWUP_SUB", GohanBalance.GrowUpMaxHpGain) : "";
        var font = FindFont(tree.Root);

        var layer = new CanvasLayer { Name = "GohanGrowthCaption", Layer = 90 };
        tree.Root.AddChild(layer);
        var root = new Control { MouseFilter = Control.MouseFilterEnum.Ignore };
        root.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        layer.AddChild(root);

        var band = new ColorRect
        {
            Color = new Color(0.06f, 0.04f, 0.03f, 0.78f),
            MouseFilter = Control.MouseFilterEnum.Ignore,
            AnchorLeft = 0f, AnchorRight = 1f, AnchorTop = 0.2f, AnchorBottom = 0.2f,
            OffsetTop = -70f, OffsetBottom = 70f,
        };
        root.AddChild(band);
        foreach (var y in new[] { 0f, 1f })
        {
            band.AddChild(new ColorRect
            {
                Color = Gold with { A = 0.85f },
                MouseFilter = Control.MouseFilterEnum.Ignore,
                AnchorRight = 1f, AnchorTop = y, AnchorBottom = y,
                OffsetTop = y == 0f ? 0f : -3f, OffsetBottom = y == 0f ? 3f : 0f,
            });
        }

        var row = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore, Alignment = BoxContainer.AlignmentMode.Center };
        row.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        row.AddThemeConstantOverride("separation", 28);
        band.AddChild(row);

        var tex = ResourceLoader.Load<Texture2D>($"res://Gohan/Images/Charui/shop_{form.ToLowerInvariant()}.png");
        if (tex != null)
        {
            row.AddChild(new TextureRect
            {
                Texture = tex,
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                CustomMinimumSize = new Vector2(150f, 150f),
                TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
                MouseFilter = Control.MouseFilterEnum.Ignore,
            });
        }

        var text = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore, Alignment = BoxContainer.AlignmentMode.Center };
        text.AddThemeConstantOverride("separation", 2);
        row.AddChild(text);
        text.AddChild(MakeLabel(font, title, 24, Cream.Darkened(0.15f)));
        text.AddChild(MakeLabel(font, name, 52, Gold));
        if (sub.Length > 0)
        {
            text.AddChild(MakeLabel(font, sub, 22, Cream));
        }

        root.Modulate = Colors.Transparent;
        row.Position += new Vector2(-60f, 0f);
        var tween = layer.CreateTween();
        tween.TweenProperty(root, "modulate:a", 1f, 0.35f);
        tween.Parallel().TweenProperty(row, "position:x", row.Position.X + 60f, 0.5f)
            .SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
        tween.TweenInterval(2.4f);
        tween.TweenProperty(root, "modulate:a", 0f, 0.6f);
        tween.TweenCallback(Callable.From(layer.QueueFree));
    }

    private static Label MakeLabel(Font font, string text, int size, Color color)
    {
        var label = new Label { Text = text, MouseFilter = Control.MouseFilterEnum.Ignore };
        if (font != null)
        {
            label.AddThemeFontOverride("font", font);
        }

        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_color", color);
        label.AddThemeColorOverride("font_outline_color", Ink);
        label.AddThemeConstantOverride("outline_size", 8);
        return label;
    }

    // 借场景里现成标签的字体（自带中日韩字形回退）。
    private static Font FindFont(Node root)
    {
        foreach (var node in root.FindChildren("*", "Label", true, false))
        {
            if (node is Label label && label.IsVisibleInTree())
            {
                return label.GetThemeFont("font");
            }
        }

        return null;
    }

    private static string Loc(string key, params object[] args)
    {
        var text = new LocString("gameplay_ui", key).GetRawText();
        return args.Length == 0 ? text : string.Format(text, args);
    }
}
