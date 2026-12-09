using OneColumnEncoder.UI;
using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace OneColumnEncoder.Components;

/// <summary>
/// Shared palette and text helpers for the repart timeline tracks. Colors follow
/// the app's existing dark timeline palette; only the four divider kinds and the
/// mask hatch introduce their own colors.
/// </summary>
internal static class RepartTrackTheme
{
    public static readonly Brush WindowBackground = Frozen("#121212");
    public static readonly Brush TrackBackground = Frozen("#241A2E");
    public static readonly Brush TrackBackgroundAlt = Frozen("#2C2137");
    public static readonly Brush LabelBackground = Frozen("#1B1424");
    public static readonly Brush Separator = Frozen("#6B4A82");
    public static readonly Brush SeparatorSoft = Frozen("#3D2D4D");
    public static readonly Brush Primary = Frozen("#E9ECEF");
    public static readonly Brush Secondary = Frozen("#AEB7BE");
    public static readonly Brush Tertiary = Frozen("#8A949B");
    public static readonly Brush Disabled = Frozen("#6E787F");
    public static readonly Brush Yellow = Frozen("#FFC400");
    public static readonly Brush SplitColor = Frozen("#E9ECEF");
    public static readonly Brush RippleRightColor = Frozen("#FFA23A");
    public static readonly Brush RippleLeftColor = Frozen("#5B82E8");
    public static readonly Brush ChapterColor = Frozen("#74BFB1");
    public static readonly Brush InvalidColor = Frozen("#77776F");
    public static readonly Brush Dim = Frozen("#B3000000");

    public static readonly DrawingBrush MaskStripes = CreateMaskStripes();

    public static readonly (Brush Top, Brush Body)[] SourcePalette =
    [
        (Frozen("#74B4C2"), Frozen("#142027")),
        (Frozen("#74BFB1"), Frozen("#142320")),
        (Frozen("#E0B23A"), Frozen("#2A2412")),
        (Frozen("#B57BD0"), Frozen("#211A2A")),
        (Frozen("#F07A75"), Frozen("#2A1A1A")),
        (Frozen("#B08BC0"), Frozen("#221A2A")),
        (Frozen("#DCC7DC"), Frozen("#2A242A")),
        (Frozen("#5F9B98"), Frozen("#173333"))
    ];

    public static (Brush Top, Brush Body) SourceColors(string filePath) =>
        SourcePalette[PaletteIndex(filePath)];

    public static Brush ColorFor(Models.RepartDividerKind kind, bool isValid)
    {
        if (!isValid) return InvalidColor;
        return kind switch
        {
            Models.RepartDividerKind.RippleRightDelete => RippleRightColor,
            Models.RepartDividerKind.RippleLeftDelete => RippleLeftColor,
            Models.RepartDividerKind.Chapter => ChapterColor,
            _ => SplitColor
        };
    }

    public static string SymbolFor(Models.RepartDividerKind kind) => kind switch
    {
        Models.RepartDividerKind.RippleRightDelete => Models.Lang.RepartLangProvider.DividerToolRippleRightShort,
        Models.RepartDividerKind.RippleLeftDelete => Models.Lang.RepartLangProvider.DividerToolRippleLeftShort,
        Models.RepartDividerKind.Chapter => Models.Lang.RepartLangProvider.DividerToolChapterShort,
        _ => Models.Lang.RepartLangProvider.DividerToolSplitShort
    };

    public static FormattedText Text(
        string? text,
        double size,
        Brush brush,
        bool monospace = false,
        bool bold = false,
        double maxWidth = 0d,
        TextAlignment alignment = TextAlignment.Left,
        double pixelsPerDip = 1d)
    {
        FontFamily family = monospace ? AppFontProvider.CodeFont : AppFontProvider.UiFont;
        Typeface typeface = new(
            family,
            FontStyles.Normal,
            bold ? FontWeights.SemiBold : FontWeights.Normal,
            FontStretches.Normal);
        FormattedText formatted = new(
            text ?? string.Empty,
            CultureInfo.CurrentUICulture,
            FlowDirection.LeftToRight,
            typeface,
            size,
            brush,
            pixelsPerDip)
        {
            TextAlignment = alignment
        };

        if (maxWidth > 0d)
        {
            formatted.MaxTextWidth = Math.Max(1d, maxWidth);
            formatted.Trimming = TextTrimming.CharacterEllipsis;
        }

        return formatted;
    }

    public static double MeasureText(
        string? text,
        double size,
        bool monospace = false,
        bool bold = false,
        double pixelsPerDip = 1d) =>
        text == null
            ? 0d
            : Text(text, size, Primary, monospace, bold, pixelsPerDip: pixelsPerDip).WidthIncludingTrailingWhitespace;

    public static void DrawRightAligned(
        DrawingContext dc,
        string? text,
        double right,
        double y,
        double size,
        Brush brush,
        bool monospace = false,
        bool bold = false,
        double maxWidth = 0d,
        double pixelsPerDip = 1d)
    {
        if (string.IsNullOrEmpty(text)) return;

        FormattedText formatted = Text(text, size, brush, monospace, bold, maxWidth, TextAlignment.Right, pixelsPerDip);
        double width = formatted.MaxTextWidth > 0d
            ? Math.Min(formatted.MaxTextWidth, formatted.WidthIncludingTrailingWhitespace)
            : formatted.WidthIncludingTrailingWhitespace;
        dc.DrawText(formatted, new Point(right - width, y));
    }

    private static int PaletteIndex(string filePath)
    {
        // FNV-1a keeps a source's color stable across reordering and undo.
        uint hash = 2166136261;
        foreach (char c in filePath ?? string.Empty)
        {
            hash ^= char.ToUpperInvariant(c);
            hash *= 16777619;
        }
        return (int)(hash % (uint)SourcePalette.Length);
    }

    private static SolidColorBrush Frozen(string hex)
    {
        SolidColorBrush brush = new((Color)ColorConverter.ConvertFromString(hex));
        brush.Freeze();
        return brush;
    }

    private static DrawingBrush CreateMaskStripes()
    {
        DrawingGroup group = new();
        group.Children.Add(new GeometryDrawing(
            Frozen("#2A2130"),
            null,
            new RectangleGeometry(new Rect(0, 0, 8, 8))));
        group.Children.Add(new GeometryDrawing(
            null,
            new Pen(Frozen("#5A4B66"), 2.2),
            new LineGeometry(new Point(-2, 10), new Point(10, -2))));

        DrawingBrush brush = new(group)
        {
            TileMode = TileMode.Tile,
            Viewport = new Rect(0, 0, 8, 8),
            ViewportUnits = BrushMappingMode.Absolute,
            Stretch = Stretch.None
        };
        brush.Freeze();
        return brush;
    }
}
