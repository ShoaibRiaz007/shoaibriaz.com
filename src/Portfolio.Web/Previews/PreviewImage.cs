using SkiaSharp;

namespace Portfolio.Previews;

/// <summary>Draws the 1200×630 image a link shows when it is shared (og:image): the topic, the title and whose site
/// it is. Used for articles, and for projects that have no cover.</summary>
public static class PreviewImage
{
    public const int Width = 1200, Height = 630;
    private const int Margin = 80, MaxLines = 4;
    private const float LargestTitle = 76, SmallestTitle = 44;

    private static readonly SKTypeface Bold = Load("Inter_800ExtraBold.ttf");
    private static readonly SKTypeface Regular = Load("Inter_400Regular.ttf");

    public static byte[] Render(string topic, string title, string name, string site)
    {
        using var surface = SKSurface.Create(new SKImageInfo(Width, Height));
        var canvas = surface.Canvas;
        canvas.Clear(new SKColor(0x04, 0x0a, 0x15));

        using (var glow = new SKPaint { IsAntialias = true })
        {
            glow.Shader = SKShader.CreateRadialGradient(new SKPoint(Width, 0), 760,
                [new SKColor(0x38, 0xbd, 0xf8, 0x66), new SKColor(0x38, 0xbd, 0xf8, 0)], SKShaderTileMode.Clamp);
            canvas.DrawRect(0, 0, Width, Height, glow);
        }

        using var accent = new SKPaint { Color = new SKColor(0x38, 0xbd, 0xf8), IsAntialias = true };
        using var light = new SKPaint { Color = new SKColor(0xf1, 0xf5, 0xf9), IsAntialias = true };
        using var muted = new SKPaint { Color = new SKColor(0x94, 0xa3, 0xb8), IsAntialias = true };
        const float room = Width - 2 * Margin;

        canvas.DrawRoundRect(Margin, Margin, 64, 8, 4, 4, accent);
        using var small = new SKFont(Regular, 30);
        canvas.DrawText(Shorten(topic, small, room), Margin, Margin + 62, small, accent);

        var (lines, size) = FitTitle(title, room);
        using var big = new SKFont(Bold, size);
        var y = Margin + 90 + size;
        foreach (var line in lines)
        {
            canvas.DrawText(line, Margin, y, big, light);
            y += size * 1.16f;
        }

        using var strong = new SKFont(Bold, 32);
        const float baseline = Height - Margin;
        var siteWidth = small.MeasureText(site);
        canvas.DrawText(Shorten(name, strong, room - siteWidth - 40), Margin, baseline, strong, light);
        canvas.DrawText(site, Width - Margin - siteWidth, baseline, small, muted);

        using var image = surface.Snapshot();
        using var png = image.Encode(SKEncodedImageFormat.Png, 100);
        return png.ToArray();
    }

    /// <summary>The largest size at which the title fits its lines; a title too long even for the smallest is cut
    /// with an ellipsis.</summary>
    public static (IReadOnlyList<string> Lines, float Size) FitTitle(string title, float room)
    {
        for (var size = LargestTitle; ; size -= 8)
        {
            using var font = new SKFont(Bold, size);
            var lines = Wrap(title, font, room);
            if (lines.Count <= MaxLines && lines.All(l => font.MeasureText(l) <= room)) return (lines, size);
            if (size > SmallestTitle) continue;

            var kept = lines.Take(MaxLines).ToList();
            if (lines.Count > MaxLines) kept[^1] += "…";
            return (kept.Select(l => Shorten(l, font, room)).ToList(), size);
        }
    }

    private static List<string> Wrap(string text, SKFont font, float room)
    {
        var lines = new List<string>();
        var line = "";
        foreach (var word in text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
        {
            var longer = line.Length == 0 ? word : line + " " + word;
            if (line.Length > 0 && font.MeasureText(longer) > room) { lines.Add(line); line = word; }
            else line = longer;
        }
        if (line.Length > 0) lines.Add(line);
        return lines;
    }

    private static string Shorten(string text, SKFont font, float room)
    {
        if (font.MeasureText(text) <= room) return text;
        var runes = text.TrimEnd('…').EnumerateRunes().ToList();
        while (runes.Count > 0 && font.MeasureText(string.Concat(runes) + "…") > room) runes.RemoveAt(runes.Count - 1);
        return string.Concat(runes).TrimEnd() + "…";
    }

    private static SKTypeface Load(string file)
    {
        using var stream = typeof(PreviewImage).Assembly.GetManifestResourceStream("Portfolio.Previews.Fonts." + file)
            ?? throw new InvalidOperationException($"The font {file} isn't embedded.");
        return SKTypeface.FromStream(stream);
    }
}
