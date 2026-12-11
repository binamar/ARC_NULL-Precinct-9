using System.Text;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SkiaSharp;

namespace ArcNull.Graphics;

public sealed class BitmapFontAtlas : IDisposable
{
    private readonly struct GlyphInfo
    {
        public Rectangle SourceRect { get; init; }
        public float AdvanceX { get; init; }
        public float OffsetX { get; init; }
        public float OffsetY { get; init; }
    }

    private readonly Texture2D _atlasTexture;
    private readonly Dictionary<char, GlyphInfo> _glyphs = new();
    public float LineHeight { get; }
    public float BaseFontSize { get; }
    public bool IsFallbackFont { get; }

    private BitmapFontAtlas(Texture2D atlasTexture, Dictionary<char, GlyphInfo> glyphs, float lineHeight, float baseFontSize, bool isFallback)
    {
        _atlasTexture = atlasTexture;
        _glyphs = glyphs;
        LineHeight = lineHeight;
        BaseFontSize = baseFontSize;
        IsFallbackFont = isFallback;
    }

    public static BitmapFontAtlas Bake(GraphicsDevice graphicsDevice, float fontSize, bool bold = false)
    {
        const string charset =
            " !\"#$%&'()*+,-./0123456789:;<=>?@" +
            "ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`" +
            "abcdefghijklmnopqrstuvwxyz{|}~" +
            "—–‘’“”…•·°";

        using var customTypeface = SKTypeface.FromFamilyName(
            "sans-serif",
            bold ? SKFontStyleWeight.Bold : SKFontStyleWeight.Medium,
            SKFontStyleWidth.Normal,
            SKFontStyleSlant.Upright);

        // Never dispose SKTypeface.Default because SkiaSharp owns the global singleton.
        SKTypeface activeTypeface = customTypeface ?? SKTypeface.Default;

        using var font = new SKFont(activeTypeface, fontSize)
        {
            Edging = SKFontEdging.Antialias,
            Subpixel = true
        };

        font.GetFontMetrics(out SKFontMetrics metrics);
        float ascent = MathF.Max(fontSize * 0.75f, -metrics.Ascent);
        float descent = MathF.Max(fontSize * 0.2f, metrics.Descent);
        float lineHeight = MathF.Ceiling(ascent + descent + MathF.Max(0f, metrics.Leading) + 4f);

        const int atlasWidth = 1024;
        const int padding = 6;
        int cellHeight = Math.Max(24, (int)MathF.Ceiling(lineHeight + padding * 2));

        var placements = new List<(char Ch, int X, int Y, int W, int H, float Advance)>();
        int cursorX = padding;
        int cursorY = padding;

        foreach (char ch in charset)
        {
            string s = ch.ToString();
            float adv = MathF.Max(6f, font.MeasureText(s, out SKRect bounds));
            int glyphW = Math.Max(14, (int)MathF.Ceiling(MathF.Max(adv, bounds.Width)) + padding * 2 + 4);
            if (cursorX + glyphW >= atlasWidth - padding)
            {
                cursorX = padding;
                cursorY += cellHeight;
            }
            placements.Add((ch, cursorX, cursorY, glyphW, cellHeight, adv));
            cursorX += glyphW;
        }

        int atlasHeight = Math.Max(256, NextPowerOfTwo(cursorY + cellHeight + padding));
        using var bitmap = SkiaTextureFactory.CreatePremulBitmap(atlasWidth, atlasHeight);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.Transparent);

        using var shadowPaint = new SKPaint
        {
            Color = new SKColor(6, 10, 18, 220),
            IsAntialias = true,
            Style = SKPaintStyle.Fill
        };
        using var textPaint = new SKPaint
        {
            Color = SKColors.White,
            IsAntialias = true,
            Style = SKPaintStyle.Fill
        };

        var glyphMap = new Dictionary<char, GlyphInfo>();
        foreach (var item in placements)
        {
            string s = item.Ch.ToString();
            float drawX = item.X + padding;
            float drawY = item.Y + padding + ascent;

            canvas.DrawText(s, drawX + 2f, drawY + 2f, SKTextAlign.Left, font, shadowPaint);
            canvas.DrawText(s, drawX, drawY, SKTextAlign.Left, font, textPaint);

            glyphMap[item.Ch] = new GlyphInfo
            {
                SourceRect = new Rectangle(item.X, item.Y, item.W, item.H),
                AdvanceX = item.Advance,
                OffsetX = -padding,
                OffsetY = -padding
            };
        }

        canvas.Flush();
        Texture2D tex = SkiaTextureFactory.CreateTextureFromBitmap(graphicsDevice, bitmap);
        return new BitmapFontAtlas(tex, glyphMap, lineHeight, fontSize, isFallback: false);
    }

    // TEMP FALLBACK: Pure-C# 5x7 pixel bitmap font used only if SkiaSharp font baking fails on device.
    // Replaces SkiaSharp SKTypeface/SKFont atlas so UI text remains readable without native font dependencies.
    public static BitmapFontAtlas CreateFallbackPixelFont(GraphicsDevice graphicsDevice, float targetFontSize)
    {
        const int glyphCols = 16;
        const int cellW = 16;
        const int cellH = 24;
        const int scale = 2;
        const int texW = glyphCols * cellW;
        const int texH = 8 * cellH;

        Color[] pixels = new Color[texW * texH];
        var glyphs = new Dictionary<char, GlyphInfo>();

        for (int code = 32; code <= 126; code++)
        {
            char ch = (char)code;
            int idx = code - 32;
            int cx = (idx % glyphCols) * cellW;
            int cy = (idx / glyphCols) * cellH;

            byte[] rows = GetMini5x7Bitmap(ch);
            for (int r = 0; r < 7; r++)
            {
                byte bits = rows[r];
                for (int c = 0; c < 5; c++)
                {
                    if ((bits & (1 << (4 - c))) == 0) continue;
                    for (int sy = 0; sy < scale; sy++)
                    {
                        for (int sx = 0; sx < scale; sx++)
                        {
                            int px = cx + 2 + c * scale + sx;
                            int py = cy + 4 + r * scale + sy;
                            if (px + 1 < texW && py + 1 < texH)
                            {
                                pixels[(py + 1) * texW + (px + 1)] = new Color(8, 12, 22, 220);
                            }
                            pixels[py * texW + px] = Color.White;
                        }
                    }
                }
            }

            glyphs[ch] = new GlyphInfo
            {
                SourceRect = new Rectangle(cx, cy, cellW, cellH),
                AdvanceX = 14f,
                OffsetX = 0f,
                OffsetY = 0f
            };
        }

        // Map common Unicode punctuation to ASCII equivalents
        glyphs['—'] = glyphs['-'];
        glyphs['–'] = glyphs['-'];
        glyphs['‘'] = glyphs['\''];
        glyphs['’'] = glyphs['\''];
        glyphs['“'] = glyphs['"'];
        glyphs['”'] = glyphs['"'];
        glyphs['…'] = glyphs['.'];
        glyphs['•'] = glyphs['*'];

        var tex = new Texture2D(graphicsDevice, texW, texH, false, SurfaceFormat.Color);
        tex.SetData(pixels);

        float ratio = MathF.Max(1f, targetFontSize / 24f);
        return new BitmapFontAtlas(tex, glyphs, cellH * ratio, targetFontSize, isFallback: true);
    }

    private static byte[] GetMini5x7Bitmap(char ch)
    {
        return char.ToUpperInvariant(ch) switch
        {
            'A' => new byte[] { 14, 17, 17, 31, 17, 17, 17 },
            'B' => new byte[] { 30, 17, 17, 30, 17, 17, 30 },
            'C' => new byte[] { 14, 17, 16, 16, 16, 17, 14 },
            'D' => new byte[] { 30, 17, 17, 17, 17, 17, 30 },
            'E' => new byte[] { 31, 16, 16, 30, 16, 16, 31 },
            'F' => new byte[] { 31, 16, 16, 30, 16, 16, 16 },
            'G' => new byte[] { 14, 17, 16, 23, 17, 17, 15 },
            'H' => new byte[] { 17, 17, 17, 31, 17, 17, 17 },
            'I' => new byte[] { 14, 4, 4, 4, 4, 4, 14 },
            'J' => new byte[] { 7, 2, 2, 2, 18, 18, 12 },
            'K' => new byte[] { 17, 18, 20, 24, 20, 18, 17 },
            'L' => new byte[] { 16, 16, 16, 16, 16, 16, 31 },
            'M' => new byte[] { 17, 27, 21, 21, 17, 17, 17 },
            'N' => new byte[] { 17, 25, 21, 19, 17, 17, 17 },
            'O' => new byte[] { 14, 17, 17, 17, 17, 17, 14 },
            'P' => new byte[] { 30, 17, 17, 30, 16, 16, 16 },
            'Q' => new byte[] { 14, 17, 17, 17, 21, 18, 13 },
            'R' => new byte[] { 30, 17, 17, 30, 20, 18, 17 },
            'S' => new byte[] { 15, 16, 16, 14, 1, 1, 30 },
            'T' => new byte[] { 31, 4, 4, 4, 4, 4, 4 },
            'U' => new byte[] { 17, 17, 17, 17, 17, 17, 14 },
            'V' => new byte[] { 17, 17, 17, 17, 17, 10, 4 },
            'W' => new byte[] { 17, 17, 17, 21, 21, 27, 17 },
            'X' => new byte[] { 17, 17, 10, 4, 10, 17, 17 },
            'Y' => new byte[] { 17, 17, 10, 4, 4, 4, 4 },
            'Z' => new byte[] { 31, 1, 2, 4, 8, 16, 31 },
            '0' => new byte[] { 14, 17, 19, 21, 25, 17, 14 },
            '1' => new byte[] { 4, 12, 4, 4, 4, 4, 14 },
            '2' => new byte[] { 14, 17, 1, 6, 8, 16, 31 },
            '3' => new byte[] { 30, 1, 1, 14, 1, 1, 30 },
            '4' => new byte[] { 2, 6, 10, 18, 31, 2, 2 },
            '5' => new byte[] { 31, 16, 30, 1, 1, 17, 14 },
            '6' => new byte[] { 14, 16, 30, 17, 17, 17, 14 },
            '7' => new byte[] { 31, 1, 2, 4, 8, 8, 8 },
            '8' => new byte[] { 14, 17, 17, 14, 17, 17, 14 },
            '9' => new byte[] { 14, 17, 17, 15, 1, 1, 14 },
            '.' => new byte[] { 0, 0, 0, 0, 0, 12, 12 },
            ',' => new byte[] { 0, 0, 0, 0, 0, 4, 8 },
            ':' => new byte[] { 0, 12, 12, 0, 12, 12, 0 },
            '-' => new byte[] { 0, 0, 0, 31, 0, 0, 0 },
            '+' => new byte[] { 0, 4, 4, 31, 4, 4, 0 },
            '/' => new byte[] { 1, 2, 2, 4, 8, 8, 16 },
            '[' => new byte[] { 14, 8, 8, 8, 8, 8, 14 },
            ']' => new byte[] { 14, 2, 2, 2, 2, 2, 14 },
            '(' => new byte[] { 4, 8, 16, 16, 16, 8, 4 },
            ')' => new byte[] { 4, 2, 1, 1, 1, 2, 4 },
            '!' => new byte[] { 4, 4, 4, 4, 4, 0, 4 },
            '?' => new byte[] { 14, 17, 2, 4, 4, 0, 4 },
            '\'' => new byte[] { 4, 4, 8, 0, 0, 0, 0 },
            '"' => new byte[] { 10, 10, 0, 0, 0, 0, 0 },
            '%' => new byte[] { 25, 26, 2, 4, 8, 11, 19 },
            '>' => new byte[] { 16, 8, 4, 2, 4, 8, 16 },
            '<' => new byte[] { 2, 4, 8, 16, 8, 4, 2 },
            ' ' => new byte[] { 0, 0, 0, 0, 0, 0, 0 },
            _ => new byte[] { 31, 17, 17, 17, 17, 17, 31 }
        };
    }

    public Vector2 MeasureString(string text, float scale = 1f)
    {
        if (string.IsNullOrEmpty(text)) return Vector2.Zero;
        float effectiveScale = IsFallbackFont ? scale * (BaseFontSize / 24f) : scale;
        float maxWidth = 0f;
        float currentWidth = 0f;
        int lines = 1;

        foreach (char c in text)
        {
            if (c == '\n')
            {
                maxWidth = MathF.Max(maxWidth, currentWidth);
                currentWidth = 0f;
                lines++;
                continue;
            }
            if (_glyphs.TryGetValue(c, out GlyphInfo info) || _glyphs.TryGetValue(' ', out info))
            {
                currentWidth += info.AdvanceX * effectiveScale;
            }
        }
        maxWidth = MathF.Max(maxWidth, currentWidth);
        return new Vector2(maxWidth, lines * LineHeight * scale);
    }

    public string WrapText(string text, float maxWidth, float scale = 1f)
    {
        if (string.IsNullOrEmpty(text)) return string.Empty;
        var sb = new StringBuilder();
        string[] paragraphs = text.Split('\n');

        for (int p = 0; p < paragraphs.Length; p++)
        {
            string[] words = paragraphs[p].Split(' ');
            float lineWidth = 0f;
            float spaceW = MeasureString(" ", scale).X;

            for (int w = 0; w < words.Length; w++)
            {
                string word = words[w];
                float wordW = MeasureString(word, scale).X;
                if (lineWidth > 0f && lineWidth + spaceW + wordW > maxWidth)
                {
                    sb.Append('\n');
                    lineWidth = 0f;
                }
                else if (lineWidth > 0f)
                {
                    sb.Append(' ');
                    lineWidth += spaceW;
                }
                sb.Append(word);
                lineWidth += wordW;
            }

            if (p < paragraphs.Length - 1)
            {
                sb.Append('\n');
            }
        }

        return sb.ToString();
    }

    public void DrawText(SpriteBatch spriteBatch, string text, Vector2 position, Color color, float scale = 1f, int maxCharacters = int.MaxValue)
    {
        if (string.IsNullOrEmpty(text) || maxCharacters <= 0) return;

        float effectiveScale = IsFallbackFont ? scale * (BaseFontSize / 24f) : scale;
        float x = position.X;
        float y = position.Y;
        int drawn = 0;

        for (int i = 0; i < text.Length && drawn < maxCharacters; i++)
        {
            char c = text[i];
            if (c == '\n')
            {
                x = position.X;
                y += LineHeight * scale;
                continue;
            }

            if (!_glyphs.TryGetValue(c, out GlyphInfo info))
            {
                if (!_glyphs.TryGetValue('?', out info))
                {
                    continue;
                }
            }

            if (c != ' ')
            {
                spriteBatch.Draw(
                    _atlasTexture,
                    new Vector2(x + info.OffsetX * effectiveScale, y + info.OffsetY * effectiveScale),
                    info.SourceRect,
                    color,
                    0f,
                    Vector2.Zero,
                    effectiveScale,
                    SpriteEffects.None,
                    0f);
            }

            x += info.AdvanceX * effectiveScale;
            drawn++;
        }
    }

    private static int NextPowerOfTwo(int v)
    {
        int p = 1;
        while (p < v) p <<= 1;
        return p;
    }

    public void Dispose()
    {
        _atlasTexture.Dispose();
    }
}
