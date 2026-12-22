using System;
using Godot;

namespace GohanMod.GohanCode.Presentation;

// 选人界面顶部的「比克的试炼」面板，做成布尔玛给悟饭的赛亚超人手表：表链从屏幕左边缘伸进来（像戴在手腕上），
// 方形表壳中间是青色液晶屏，七段数码显示档位；换档时表壳上的按钮按下去、屏幕「哔」地闪两下，
// 再从表盘爆出一道变身的白光。表链右端插进一块横向滑出的说明屏。整块横着摆，只占角色信息框上方那条空白。
// 只管画和动画，文字由调用方按语言组好再传进来；左右箭头由调用方塞进 LeftSlot / RightSlot。
public partial class GohanTrialWatch : Control
{
    public const float PanelWidth = 880f;
    private const float HeadHeight = 136f;
    private const float CaseCenterX = 200f;
    private const float ScreenLeft = 392f;
    private const float ScreenWidth = PanelWidth - ScreenLeft;
    private const float ScreenTop = 12f;
    private const float BandHeight = 58f;
    private const float CaseWidth = 232f;
    private const float CaseHeight = 124f;
    private const float LinkWidth = 24f;
    private const float BodyTop = 50f;
    private const float BodyPadding = 34f;

    private static readonly Color SteelLight = new(0.93f, 0.95f, 0.97f);
    private static readonly Color Steel = new(0.72f, 0.76f, 0.8f);
    private static readonly Color SteelDark = new(0.42f, 0.46f, 0.52f);
    private static readonly Color SteelEdge = new(0.16f, 0.18f, 0.22f);
    private static readonly Color LcdBack = new(0.48f, 0.84f, 0.8f);
    private static readonly Color LcdBackDim = new(0.3f, 0.6f, 0.6f);
    private static readonly Color LcdInk = new(0.05f, 0.14f, 0.15f);
    private static readonly Color ScreenFill = new(0.06f, 0.13f, 0.16f, 0.92f);

    // 七段数码：a 上、b 右上、c 右下、d 下、e 左下、f 左上、g 中。
    private static readonly int[][] Segments =
    {
        new[] { 1, 1, 1, 1, 1, 1, 0 }, // O / 0
        new[] { 0, 1, 1, 0, 0, 0, 0 }, // 1
        new[] { 1, 1, 0, 1, 1, 0, 1 }, // 2
        new[] { 1, 1, 1, 1, 0, 0, 1 }, // 3
        new[] { 1, 0, 0, 0, 1, 1, 1 }, // F
        new[] { 1, 1, 0, 0, 1, 1, 1 }, // P
        new[] { 0, 0, 0, 0, 0, 0, 1 }, // -
    };

    private RichTextLabel _title;
    private RichTextLabel _body;
    private Font _font;
    private Control _screen;
    private Control _flashLayer;
    private int _level;
    private int _shownLevel;
    private float _height = 260f;
    private float _unfold = 1f;
    private float _press;
    private float _lcdOn = 1f;
    private float _flash;
    private float _flashSpin;
    private float _time;
    private Tween _tween;

    public Control LeftSlot { get; private set; }
    public Control RightSlot { get; private set; }

    public event Action<int, int> LevelChanged;

    private static Vector2 CaseCenter => new(CaseCenterX, HeadHeight / 2f);
    private static Rect2 CaseRect => new(CaseCenter - new Vector2(CaseWidth, CaseHeight) / 2f, new Vector2(CaseWidth, CaseHeight));
    private static Rect2 LcdRect => new(CaseRect.Position + new Vector2(30f, 30f), new Vector2(CaseWidth - 60f, CaseHeight - 56f));

    public static GohanTrialWatch Create(Font regular, Font bold)
    {
        var watch = new GohanTrialWatch
        {
            Name = "GohanTrialWatch",
            MouseFilter = MouseFilterEnum.Ignore,
            Size = new Vector2(PanelWidth, 260f),
            _font = bold ?? regular ?? ThemeDB.FallbackFont,
        };

        watch._screen = new Control
        {
            MouseFilter = MouseFilterEnum.Ignore,
            Position = new Vector2(ScreenLeft, ScreenTop),
            Size = new Vector2(0f, HeadHeight),
            ClipContents = true,
        };
        watch.AddChild(watch._screen);

        watch._title = MakeLabel(regular, bold, 19);
        watch._title.Position = new Vector2(BodyPadding, 10f);
        watch._title.Size = new Vector2(ScreenWidth - BodyPadding - 20f, 30f);
        watch._screen.AddChild(watch._title);

        watch._body = MakeLabel(regular, bold, 20);
        watch._body.Position = new Vector2(BodyPadding, BodyTop);
        watch._body.Size = new Vector2(ScreenWidth - BodyPadding - 20f, 200f);
        watch._body.AddThemeConstantOverride("line_separation", 3);
        watch._screen.AddChild(watch._body);

        var slotY = HeadHeight / 2f - 32f;
        watch.LeftSlot = new Control { MouseFilter = MouseFilterEnum.Pass, Position = new Vector2(CaseRect.Position.X - 70f, slotY), Size = new Vector2(64f, 64f) };
        watch.RightSlot = new Control { MouseFilter = MouseFilterEnum.Pass, Position = new Vector2(CaseRect.End.X + 6f, slotY), Size = new Vector2(64f, 64f) };
        watch.AddChild(watch.LeftSlot);
        watch.AddChild(watch.RightSlot);

        // 变身白光要盖过箭头和说明屏，单独一层画在最上面。
        watch._flashLayer = new Control { MouseFilter = MouseFilterEnum.Ignore, Size = new Vector2(PanelWidth, HeadHeight) };
        watch._flashLayer.Draw += watch.DrawFlash;
        watch.AddChild(watch._flashLayer);
        return watch;
    }

    private static RichTextLabel MakeLabel(Font regular, Font bold, int size)
    {
        var label = new RichTextLabel
        {
            BbcodeEnabled = true,
            FitContent = true,
            ScrollActive = false,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        if (regular != null)
        {
            label.AddThemeFontOverride("normal_font", regular);
        }

        if (bold != null)
        {
            label.AddThemeFontOverride("bold_font", bold);
        }

        label.AddThemeFontSizeOverride("normal_font_size", size);
        label.AddThemeFontSizeOverride("bold_font_size", size);
        label.AddThemeColorOverride("default_color", new Color(0.92f, 0.94f, 0.93f));
        return label;
    }

    // level：0 关闭、1~3 三档。animate=false 用于第一次打开面板：屏幕亮起，说明往下展开。
    public void SetLevel(int level, string titleBbcode, string bodyBbcode, bool animate)
    {
        var previous = _level;
        _level = Math.Clamp(level, 0, 3);
        _title.Text = GoldTags(titleBbcode);
        bodyBbcode = GoldTags(bodyBbcode);

        _tween?.Kill();
        SetFlash(0f);
        if (!animate)
        {
            _body.Text = bodyBbcode;
            _shownLevel = _level;
            _unfold = 0f;
            _lcdOn = 0f;
            CallDeferred(MethodName.Open);
            return;
        }

        var fade = _body.CreateTween();
        fade.TweenProperty(_body, "modulate:a", 0f, 0.08f);
        fade.TweenCallback(Callable.From(() =>
        {
            _body.Text = bodyBbcode;
            FitHeight(true);
        }));
        fade.TweenProperty(_body, "modulate:a", 1f, 0.14f);

        if (previous == _level)
        {
            return;
        }

        // 按钮按下 → 屏幕灭、换字、闪两下 → 档位往上加时爆一道变身白光。
        _tween = CreateTween();
        _tween.TweenMethod(Callable.From<float>(SetPress), 0f, 1f, 0.06f);
        _tween.TweenCallback(Callable.From(() =>
        {
            _shownLevel = _level;
            _lcdOn = 0f;
            QueueRedraw();
        }));
        _tween.TweenMethod(Callable.From<float>(SetPress), 1f, 0f, 0.1f).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        _tween.TweenCallback(Callable.From(() => SetLcd(1f)));
        _tween.TweenInterval(0.06f);
        _tween.TweenCallback(Callable.From(() => SetLcd(0.15f)));
        _tween.TweenInterval(0.05f);
        _tween.TweenCallback(Callable.From(() => SetLcd(1f)));
        if (_level > previous)
        {
            _flashSpin = (float)GD.RandRange(0.0, Mathf.Tau);
            _tween.TweenMethod(Callable.From<float>(SetFlash), 0f, 1f, 0.07f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
            _tween.TweenMethod(Callable.From<float>(SetFlash), 1f, 0f, 0.26f + _level * 0.04f).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.In);
        }

        LevelChanged?.Invoke(previous, _level);
    }

    // 游戏文案里的 [gold] 是官方标签控件才认的写法，这里是普通 RichTextLabel，换成同色的 color。
    private static string GoldTags(string text) => text.Replace("[gold]", "[color=#efc75e]").Replace("[/gold]", "[/color]");

    private void Open()
    {
        FitHeight(false);
        var tw = CreateTween();
        tw.TweenInterval(0.05f);
        tw.TweenCallback(Callable.From(() => SetLcd(1f)));
        tw.TweenInterval(0.05f);
        tw.TweenCallback(Callable.From(() => SetLcd(0.2f)));
        tw.TweenInterval(0.04f);
        tw.TweenCallback(Callable.From(() => SetLcd(1f)));
        tw.TweenMethod(Callable.From<float>(SetUnfold), 0f, 1f, 0.3f).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
    }

    private void SetUnfold(float v)
    {
        _unfold = v;
        ApplyHeight();
    }

    private void SetPress(float v)
    {
        _press = v;
        QueueRedraw();
    }

    private void SetLcd(float v)
    {
        _lcdOn = v;
        QueueRedraw();
    }

    private void SetFlash(float v)
    {
        _flash = v;
        _flashLayer.QueueRedraw();
    }

    private void FitHeight(bool animate)
    {
        var target = Mathf.Max(HeadHeight, ScreenTop + BodyTop + _body.GetContentHeight() + 22f);
        if (!animate)
        {
            _height = target;
            ApplyHeight();
            return;
        }

        CreateTween().TweenMethod(Callable.From<float>(v =>
            {
                _height = v;
                ApplyHeight();
            }), _height, target, 0.22f)
            .SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
    }

    // 说明屏从表链右端横着滑出来。
    private float ScreenRight => ScreenLeft + ScreenWidth * _unfold;

    private void ApplyHeight()
    {
        Size = new Vector2(PanelWidth, _height);
        _screen.Size = new Vector2(ScreenWidth * _unfold, _height - ScreenTop);
        QueueRedraw();
    }

    public override void _Process(double delta)
    {
        _time += (float)delta;
        if (_level == 3)
        {
            QueueRedraw();
        }
    }

    public override void _Draw()
    {
        DrawBand();
        DrawScreen();
        DrawCase();
        DrawLcd();
    }

    // 说明屏：深色玻璃面板，银边，表链右端插在它的左边框里。
    private void DrawScreen()
    {
        if (_unfold <= 0.01f)
        {
            return;
        }

        var rect = new Rect2(ScreenLeft, ScreenTop, ScreenRight - ScreenLeft, _height - ScreenTop);
        DrawStyleBox(Box(ScreenFill, 12, SteelDark, 3), rect);
        DrawRect(new Rect2(rect.Position.X + BodyPadding, ScreenTop + 44f, Mathf.Max(0f, rect.Size.X - BodyPadding - 20f), 2f), new Color(LcdBack, 0.35f));
        // 表链插进屏幕的那一截：一块金属卡扣压在边框上。
        var clasp = new Rect2(ScreenLeft - 10f, HeadHeight / 2f - BandHeight / 2f - 4f, 20f, BandHeight + 8f);
        DrawStyleBox(Box(Steel, 5, SteelEdge, 2), clasp);
        DrawRect(new Rect2(clasp.Position + new Vector2(4f, 4f), new Vector2(4f, clasp.Size.Y - 8f)), new Color(SteelLight, 0.9f));
    }

    // 金属表链：三排式钢带，中间一排抛光、两边拉丝，每节之间一道接缝，两头收成圆角。
    private void DrawBand()
    {
        var top = HeadHeight / 2f - BandHeight / 2f;
        // 左端伸出屏幕外，像从手腕绕过来；右端插进说明屏。
        var band = new Rect2(-30f, top, ScreenLeft + 30f, BandHeight);
        DrawStyleBox(Box(SteelDark, 14, SteelEdge, 2), band);
        var inner = band.Grow(-3f);
        var rowH = inner.Size.Y / 3f;
        DrawRect(new Rect2(inner.Position, new Vector2(inner.Size.X, rowH)), Steel);
        DrawRect(new Rect2(inner.Position + new Vector2(0f, rowH), new Vector2(inner.Size.X, rowH)), SteelLight);
        DrawRect(new Rect2(inner.Position + new Vector2(0f, rowH * 2f), new Vector2(inner.Size.X, rowH)), SteelDark.Lerp(Steel, 0.45f));
        DrawRect(new Rect2(inner.Position + new Vector2(0f, rowH + 3f), new Vector2(inner.Size.X, 3f)), new Color(1f, 1f, 1f, 0.7f));
        DrawLine(inner.Position + new Vector2(0f, rowH), inner.Position + new Vector2(inner.Size.X, rowH), new Color(SteelEdge, 0.55f), 1.5f);
        DrawLine(inner.Position + new Vector2(0f, rowH * 2f), inner.Position + new Vector2(inner.Size.X, rowH * 2f), new Color(SteelEdge, 0.55f), 1.5f);

        // 接缝：中间那排的缝和两边错开半节，跟真表链一样。
        var count = Mathf.CeilToInt(inner.Size.X / LinkWidth);
        for (var i = 0; i <= count; i++)
        {
            var x = inner.Position.X + i * LinkWidth;
            var mid = x + LinkWidth / 2f;
            Seam(x, inner.Position.Y, rowH);
            Seam(x, inner.Position.Y + rowH * 2f, rowH);
            Seam(mid, inner.Position.Y + rowH, rowH);
        }

        void Seam(float x, float y, float h)
        {
            if (x <= inner.Position.X + 2f || x >= inner.End.X - 2f)
            {
                return;
            }

            DrawLine(new Vector2(x, y + 1f), new Vector2(x, y + h - 1f), new Color(SteelEdge, 0.6f), 1.5f);
            DrawLine(new Vector2(x + 1.5f, y + 1f), new Vector2(x + 1.5f, y + h - 1f), new Color(1f, 1f, 1f, 0.45f), 1f);
        }
    }

    // 方形表壳：厚边框、四颗螺丝、顶上两个按钮（右边那个是变身钮，换档时被按下去）、底边印着胶囊公司。
    private void DrawCase()
    {
        var c = CaseRect;
        var pressDepth = _press * 5f;

        DrawButton(new Vector2(c.Position.X + 58f, c.Position.Y), 0f, false);
        DrawButton(new Vector2(c.End.X - 58f, c.Position.Y), pressDepth, true);

        DrawStyleBox(Box(SteelEdge, 26, SteelEdge, 0), c.Grow(3f));
        DrawStyleBox(Box(Steel, 24, SteelDark, 3), c);
        DrawStyleBox(Box(new Color(SteelLight, 0.9f), 20, new Color(0, 0, 0, 0), 0),
            new Rect2(c.Position + new Vector2(10f, 7f), new Vector2(c.Size.X - 20f, 16f)));
        DrawStyleBox(Box(new Color(SteelDark, 0.6f), 18, new Color(0, 0, 0, 0), 0),
            new Rect2(c.Position.X + 12f, c.End.Y - 18f, c.Size.X - 24f, 10f));

        foreach (var corner in new[] { new Vector2(14f, 14f), new Vector2(c.Size.X - 14f, 14f), new Vector2(14f, c.Size.Y - 14f), new Vector2(c.Size.X - 14f, c.Size.Y - 14f) })
        {
            var p = c.Position + corner;
            DrawCircle(p, 4.5f, SteelEdge);
            DrawCircle(p, 3.2f, SteelLight);
            DrawLine(p - new Vector2(2.2f, -2.2f), p + new Vector2(2.2f, -2.2f), SteelDark, 1.2f);
        }

        var lcd = LcdRect;
        DrawStyleBox(Box(SteelEdge, 8, SteelEdge, 0), lcd.Grow(5f));
        DrawString(_font, new Vector2(c.Position.X, c.End.Y - 8f), "CAPSULE CORP.", HorizontalAlignment.Center, c.Size.X, 11, new Color(SteelEdge, 0.75f));
    }

    private void DrawButton(Vector2 bottomCenter, float depth, bool accent)
    {
        var rect = new Rect2(bottomCenter + new Vector2(-14f, -12f + depth), new Vector2(28f, 16f));
        DrawStyleBox(Box(accent ? new Color(0.86f, 0.3f, 0.22f) : Steel, 5, SteelEdge, 2), rect);
        DrawRect(new Rect2(rect.Position + new Vector2(4f, 3f), new Vector2(rect.Size.X - 8f, 3f)), new Color(1f, 1f, 1f, 0.55f));
    }

    // 液晶屏：青色背光、没亮的笔画留一点淡影，中间七段数码写 OFF 或 P-1~P-3，右边三格档位条。
    private void DrawLcd()
    {
        var lcd = LcdRect;
        var back = LcdBackDim.Lerp(LcdBack, _lcdOn);
        if (_level == 3)
        {
            back = back.Lerp(new Color(0.62f, 0.95f, 0.88f), 0.25f + 0.25f * Mathf.Sin(_time * 5f));
        }

        DrawStyleBox(Box(back, 6, new Color(0, 0, 0, 0), 0), lcd);
        DrawRect(new Rect2(lcd.Position + new Vector2(6f, 4f), new Vector2(lcd.Size.X - 12f, 6f)), new Color(1f, 1f, 1f, 0.18f));

        var text = _shownLevel == 0 ? "OFF" : "P-" + _shownLevel;
        var digitH = lcd.Size.Y - 22f;
        var digitW = digitH * 0.52f;
        var gap = digitW * 0.38f;
        var totalW = digitW * 3f + gap * 2f;
        var start = new Vector2(lcd.Position.X + (lcd.Size.X - 26f - totalW) / 2f, lcd.Position.Y + 12f);
        var ink = new Color(LcdInk, Mathf.Lerp(0.15f, 1f, _lcdOn));
        for (var i = 0; i < 3; i++)
        {
            var origin = start + new Vector2(i * (digitW + gap), 0f);
            DrawDigit(origin, digitW, digitH, Segments[0], new Color(LcdInk, 0.08f), true);
            DrawDigit(origin, digitW, digitH, Segments[SegmentIndex(text[i])], ink, false);
        }

        var barX = lcd.End.X - 22f;
        for (var i = 0; i < 3; i++)
        {
            var on = _shownLevel > 2 - i;
            DrawRect(new Rect2(barX, lcd.Position.Y + 10f + i * 9f, 12f, 6f), on ? ink : new Color(LcdInk, 0.1f));
        }
    }

    private static int SegmentIndex(char ch) => ch switch
    {
        'O' => 0,
        '1' => 1,
        '2' => 2,
        '3' => 3,
        'F' => 4,
        'P' => 5,
        _ => 6,
    };

    // 一个七段数码，笔画是两头削尖的六边形，略微右斜。
    private void DrawDigit(Vector2 origin, float w, float h, int[] on, Color color, bool all)
    {
        var t = w * 0.2f;
        var half = h / 2f;
        Vector2 Skew(Vector2 p) => origin + new Vector2(p.X + (h - p.Y) * 0.1f, p.Y);
        void Horizontal(float y)
        {
            DrawColoredPolygon(new[]
            {
                Skew(new Vector2(t * 0.6f, y)), Skew(new Vector2(t * 1.1f, y - t / 2f)), Skew(new Vector2(w - t * 1.1f, y - t / 2f)),
                Skew(new Vector2(w - t * 0.6f, y)), Skew(new Vector2(w - t * 1.1f, y + t / 2f)), Skew(new Vector2(t * 1.1f, y + t / 2f)),
            }, color);
        }

        void Vertical(float x, float y0, float y1)
        {
            DrawColoredPolygon(new[]
            {
                Skew(new Vector2(x, y0 + t * 0.6f)), Skew(new Vector2(x + t / 2f, y0 + t * 1.1f)), Skew(new Vector2(x + t / 2f, y1 - t * 1.1f)),
                Skew(new Vector2(x, y1 - t * 0.6f)), Skew(new Vector2(x - t / 2f, y1 - t * 1.1f)), Skew(new Vector2(x - t / 2f, y0 + t * 1.1f)),
            }, color);
        }

        if (all || on[0] == 1) Horizontal(t / 2f);
        if (all || on[1] == 1) Vertical(w - t / 2f, 0f, half);
        if (all || on[2] == 1) Vertical(w - t / 2f, half, h);
        if (all || on[3] == 1) Horizontal(h - t / 2f);
        if (all || on[4] == 1) Vertical(t / 2f, half, h);
        if (all || on[5] == 1) Vertical(t / 2f, 0f, half);
        if (all || on[6] == 1) Horizontal(half);
    }

    // 变身白光：屏幕整块发白，十几道光芒从表盘射出去，越高档光芒越长。
    private void DrawFlash()
    {
        if (_flash <= 0.01f)
        {
            return;
        }

        var center = LcdRect.GetCenter();
        var reach = 120f + _level * 70f;
        const int rays = 14;
        for (var i = 0; i < rays; i++)
        {
            var angle = _flashSpin + Mathf.Tau * i / rays + (i % 2) * 0.09f;
            var length = reach * (i % 2 == 0 ? 1f : 0.6f) * (0.55f + 0.45f * _flash);
            var dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle) * 0.55f);
            var side = new Vector2(-dir.Y, dir.X) * (7f * _flash);
            _flashLayer.DrawPolygon(new[] { center + side, center + dir * length, center - side },
                new[] { new Color(1f, 1f, 0.96f, 0.85f * _flash), new Color(0.7f, 1f, 0.95f, 0f), new Color(1f, 1f, 0.96f, 0.85f * _flash) });
        }

        var glow = LcdRect.Grow(10f * _flash);
        _flashLayer.DrawStyleBox(Box(new Color(1f, 1f, 1f, 0.55f * _flash * _flash), 10, new Color(0, 0, 0, 0), 0), glow);
        _flashLayer.DrawCircle(center, 40f * _flash, new Color(1f, 1f, 0.95f, 0.35f * _flash));
    }

    private static StyleBoxFlat Box(Color fill, int radius, Color border, int borderWidth)
    {
        var box = new StyleBoxFlat { BgColor = fill, BorderColor = border, AntiAliasing = true };
        box.SetCornerRadiusAll(radius);
        box.SetBorderWidthAll(borderWidth);
        return box;
    }
}
