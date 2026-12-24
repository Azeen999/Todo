using System.Collections.Generic;
using System.Linq;
using System.Windows.Media;
using Brush = System.Windows.Media.Brush;
using Color = System.Windows.Media.Color;
using SolidColorBrush = System.Windows.Media.SolidColorBrush;

namespace PaperTodo;

internal sealed record PaperColorTagPalette(
    string Id,
    string DisplayNameZh,
    string DisplayNameEn,
    Color LightPaper,
    Color LightBorder,
    Color LightDot,
    Color LightTitleTint,
    Color DarkPaper,
    Color DarkBorder,
    Color DarkDot,
    Color DarkTitleTint)
{
    public string DisplayName => string.Equals(
        UiLanguages.EffectiveUiCulture.TwoLetterISOLanguageName,
        "zh",
        StringComparison.OrdinalIgnoreCase)
        ? DisplayNameZh
        : DisplayNameEn;
}

internal static class PaperColorTags
{
    // 待办色系（偏暖柔 / 清爽温润系）
    public const string Amber = "amber";
    public const string Sage = "sage";
    public const string Mist = "mist";
    public const string Rose = "rose";
    public const string Lavender = "lavender";
    public const string Clay = "clay";

    // 笔记色系（偏静谧书卷 / 雅致冷润系，与待办 6 色完全区分）
    public const string Celadon = "celadon";
    public const string Indigo = "indigo";
    public const string Olive = "olive";
    public const string Plum = "plum";
    public const string Sky = "sky";
    public const string Slate = "slate";

    public static readonly PaperColorTagPalette[] TodoPalettes =
    {
        new(
            Amber, "暖杏", "Warm Amber",
            LightPaper: Color.FromRgb(255, 249, 234),
            LightBorder: Color.FromRgb(227, 209, 171),
            LightDot: Color.FromRgb(201, 158, 86),
            LightTitleTint: Color.FromRgb(148, 114, 56),
            DarkPaper: Color.FromRgb(35, 32, 27),
            DarkBorder: Color.FromRgb(79, 70, 57),
            DarkDot: Color.FromRgb(207, 168, 102),
            DarkTitleTint: Color.FromRgb(226, 200, 150)),
        new(
            Sage, "青苔", "Soft Sage",
            LightPaper: Color.FromRgb(242, 248, 241),
            LightBorder: Color.FromRgb(198, 218, 196),
            LightDot: Color.FromRgb(122, 166, 130),
            LightTitleTint: Color.FromRgb(78, 118, 86),
            DarkPaper: Color.FromRgb(27, 33, 29),
            DarkBorder: Color.FromRgb(61, 77, 65),
            DarkDot: Color.FromRgb(132, 179, 141),
            DarkTitleTint: Color.FromRgb(166, 206, 174)),
        new(
            Mist, "雾蓝", "Mist Blue",
            LightPaper: Color.FromRgb(241, 246, 251),
            LightBorder: Color.FromRgb(195, 211, 229),
            LightDot: Color.FromRgb(118, 152, 194),
            LightTitleTint: Color.FromRgb(76, 108, 146),
            DarkPaper: Color.FromRgb(27, 32, 39),
            DarkBorder: Color.FromRgb(60, 72, 89),
            DarkDot: Color.FromRgb(130, 166, 209),
            DarkTitleTint: Color.FromRgb(168, 196, 230)),
        new(
            Rose, "浅藕", "Dusty Rose",
            LightPaper: Color.FromRgb(252, 243, 244),
            LightBorder: Color.FromRgb(228, 199, 204),
            LightDot: Color.FromRgb(198, 136, 148),
            LightTitleTint: Color.FromRgb(152, 92, 104),
            DarkPaper: Color.FromRgb(36, 29, 31),
            DarkBorder: Color.FromRgb(82, 62, 67),
            DarkDot: Color.FromRgb(206, 146, 158),
            DarkTitleTint: Color.FromRgb(226, 178, 188)),
        new(
            Lavender, "淡紫", "Soft Lavender",
            LightPaper: Color.FromRgb(245, 243, 251),
            LightBorder: Color.FromRgb(208, 200, 227),
            LightDot: Color.FromRgb(151, 136, 191),
            LightTitleTint: Color.FromRgb(108, 94, 146),
            DarkPaper: Color.FromRgb(32, 30, 38),
            DarkBorder: Color.FromRgb(71, 65, 87),
            DarkDot: Color.FromRgb(165, 151, 204),
            DarkTitleTint: Color.FromRgb(196, 184, 226)),
        new(
            Clay, "柔陶", "Warm Clay",
            LightPaper: Color.FromRgb(251, 244, 239),
            LightBorder: Color.FromRgb(225, 202, 188),
            LightDot: Color.FromRgb(196, 142, 114),
            LightTitleTint: Color.FromRgb(150, 102, 78),
            DarkPaper: Color.FromRgb(36, 30, 27),
            DarkBorder: Color.FromRgb(82, 66, 58),
            DarkDot: Color.FromRgb(206, 155, 128),
            DarkTitleTint: Color.FromRgb(226, 186, 164)),
    };

    public static readonly PaperColorTagPalette[] NotePalettes =
    {
        new(
            Celadon, "青瓷", "Celadon Teal",
            LightPaper: Color.FromRgb(239, 247, 246),
            LightBorder: Color.FromRgb(192, 220, 218),
            LightDot: Color.FromRgb(100, 163, 158),
            LightTitleTint: Color.FromRgb(64, 118, 114),
            DarkPaper: Color.FromRgb(26, 34, 34),
            DarkBorder: Color.FromRgb(58, 80, 80),
            DarkDot: Color.FromRgb(115, 181, 176),
            DarkTitleTint: Color.FromRgb(154, 208, 204)),
        new(
            Indigo, "靛蓝", "Quiet Indigo",
            LightPaper: Color.FromRgb(242, 243, 250),
            LightBorder: Color.FromRgb(198, 203, 228),
            LightDot: Color.FromRgb(112, 125, 184),
            LightTitleTint: Color.FromRgb(76, 88, 142),
            DarkPaper: Color.FromRgb(29, 31, 40),
            DarkBorder: Color.FromRgb(64, 69, 94),
            DarkDot: Color.FromRgb(132, 145, 204),
            DarkTitleTint: Color.FromRgb(172, 182, 228)),
        new(
            Olive, "橄榄", "Soft Olive",
            LightPaper: Color.FromRgb(247, 248, 239),
            LightBorder: Color.FromRgb(215, 220, 192),
            LightDot: Color.FromRgb(155, 163, 104),
            LightTitleTint: Color.FromRgb(110, 118, 68),
            DarkPaper: Color.FromRgb(33, 34, 27),
            DarkBorder: Color.FromRgb(75, 78, 59),
            DarkDot: Color.FromRgb(171, 179, 120),
            DarkTitleTint: Color.FromRgb(204, 210, 162)),
        new(
            Plum, "梅紫", "Muted Plum",
            LightPaper: Color.FromRgb(249, 242, 247),
            LightBorder: Color.FromRgb(222, 198, 215),
            LightDot: Color.FromRgb(179, 125, 165),
            LightTitleTint: Color.FromRgb(134, 86, 122),
            DarkPaper: Color.FromRgb(36, 29, 34),
            DarkBorder: Color.FromRgb(82, 62, 77),
            DarkDot: Color.FromRgb(194, 140, 180),
            DarkTitleTint: Color.FromRgb(218, 176, 208)),
        new(
            Sky, "晴空", "Clear Sky",
            LightPaper: Color.FromRgb(239, 247, 252),
            LightBorder: Color.FromRgb(189, 217, 234),
            LightDot: Color.FromRgb(98, 158, 194),
            LightTitleTint: Color.FromRgb(64, 114, 146),
            DarkPaper: Color.FromRgb(25, 33, 39),
            DarkBorder: Color.FromRgb(57, 77, 90),
            DarkDot: Color.FromRgb(116, 176, 212),
            DarkTitleTint: Color.FromRgb(156, 204, 232)),
        new(
            Slate, "银月", "Moon Slate",
            LightPaper: Color.FromRgb(244, 245, 247),
            LightBorder: Color.FromRgb(207, 212, 220),
            LightDot: Color.FromRgb(132, 141, 155),
            LightTitleTint: Color.FromRgb(88, 96, 108),
            DarkPaper: Color.FromRgb(30, 32, 36),
            DarkBorder: Color.FromRgb(69, 73, 82),
            DarkDot: Color.FromRgb(152, 161, 176),
            DarkTitleTint: Color.FromRgb(186, 194, 208)),
    };

    private static readonly Dictionary<string, PaperColorTagPalette> TodoById =
        TodoPalettes.ToDictionary(p => p.Id, StringComparer.OrdinalIgnoreCase);

    private static readonly Dictionary<string, PaperColorTagPalette> NoteById =
        NotePalettes.ToDictionary(p => p.Id, StringComparer.OrdinalIgnoreCase);

    private static readonly Dictionary<uint, SolidColorBrush> BrushCache = new();

    public static PaperColorTagPalette[] PalettesForType(string? paperType) =>
        paperType == PaperTypes.Note ? NotePalettes : TodoPalettes;

    private static Dictionary<string, PaperColorTagPalette> LookupForType(string? paperType) =>
        paperType == PaperTypes.Note ? NoteById : TodoById;

    public static string Normalize(string? id, string? paperType) =>
        !string.IsNullOrWhiteSpace(id) && LookupForType(paperType).TryGetValue(id.Trim(), out var palette)
            ? palette.Id
            : "";

    public static PaperColorTagPalette? ResolveForPaper(PaperData? paper)
    {
        if (paper == null)
        {
            return null;
        }

        var palettes = PalettesForType(paper.Type);
        var lookup = LookupForType(paper.Type);
        if (!string.IsNullOrWhiteSpace(paper.ColorTag) &&
            lookup.TryGetValue(paper.ColorTag.Trim(), out var palette))
        {
            return palette;
        }

        var hash = 0;
        var id = paper.Id ?? "";
        for (var i = 0; i < id.Length; i++)
        {
            hash = unchecked((hash * 31) + id[i]);
        }

        var index = Math.Abs(hash) % palettes.Length;
        return palettes[index];
    }

    public static string PickNextColorTag(string paperType, IEnumerable<PaperData> existingPapers)
    {
        var normalizedType = paperType == PaperTypes.Note ? PaperTypes.Note : PaperTypes.Todo;
        var palettes = PalettesForType(normalizedType);
        var counts = palettes.ToDictionary(p => p.Id, _ => 0, StringComparer.OrdinalIgnoreCase);
        foreach (var paper in existingPapers)
        {
            if (paper.Type != normalizedType)
            {
                continue;
            }

            var resolved = ResolveForPaper(paper);
            if (resolved != null && counts.ContainsKey(resolved.Id))
            {
                counts[resolved.Id]++;
            }
        }

        var minCount = counts.Values.Min();
        foreach (var palette in palettes)
        {
            if (counts[palette.Id] == minCount)
            {
                return palette.Id;
            }
        }

        return palettes[0].Id;
    }

    public static string NextColorTag(string paperType, string? currentId)
    {
        var palettes = PalettesForType(paperType);
        if (string.IsNullOrWhiteSpace(currentId))
        {
            return palettes[0].Id;
        }

        for (var i = 0; i < palettes.Length; i++)
        {
            if (string.Equals(palettes[i].Id, currentId.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                return palettes[(i + 1) % palettes.Length].Id;
            }
        }

        return palettes[0].Id;
    }

    public static Brush PaperBrush(PaperColorTagPalette palette, bool isDark) =>
        Solid(isDark ? palette.DarkPaper : palette.LightPaper);

    public static Brush BorderBrush(PaperColorTagPalette palette, bool isDark) =>
        Solid(isDark ? palette.DarkBorder : palette.LightBorder);

    public static Brush DotBrush(PaperColorTagPalette palette, bool isDark) =>
        Solid(isDark ? palette.DarkDot : palette.LightDot);

    public static Brush TitleBarBrush(PaperColorTagPalette palette, bool isDark, bool opaque)
    {
        var paper = isDark ? palette.DarkPaper : palette.LightPaper;
        var tint = isDark ? palette.DarkTitleTint : palette.LightTitleTint;
        var alpha = (byte)(isDark ? 18 : 12);
        return opaque
            ? Solid(Mix(paper, tint, alpha / 255.0))
            : Solid(Color.FromArgb(alpha, tint.R, tint.G, tint.B));
    }

    private static SolidColorBrush Solid(Color c)
    {
        uint key = ((uint)c.A << 24) | ((uint)c.R << 16) | ((uint)c.G << 8) | c.B;
        if (BrushCache.TryGetValue(key, out var cached))
        {
            return cached;
        }

        var brush = new SolidColorBrush(c);
        brush.Freeze();
        BrushCache[key] = brush;
        return brush;
    }

    private static Color Mix(Color a, Color b, double t) => Color.FromRgb(
        (byte)(a.R + (b.R - a.R) * t),
        (byte)(a.G + (b.G - a.G) * t),
        (byte)(a.B + (b.B - a.B) * t));
}
