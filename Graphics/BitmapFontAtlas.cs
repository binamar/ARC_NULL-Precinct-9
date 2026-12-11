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

    private BitmapFontAtlas(Texture2D atlasTexture, Dictionary<char, GlyphInfo> glyphs, float lineHeight, float baseFontSize)
    {
        _atlasTexture = atlasTexture;
        _glyphs = glyphs;
        LineHeight = lineHeight;
        BaseFontSize = baseFontSize;
    }

    public static BitmapFontAtlas Bake(GraphicsDevice graphicsDevice, float fontSize, bool bold = false)
    {
        const string charset =
            " !\"#$%&'()*+,-./0123456789:;<=>?@" +
            "ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`" +
            "abcdefghijklmnopqrstuvwxyz{|}~" +
            "—–‘’“”…•·°";

        using var typeface = SKTypeface.FromFamilyName(
            "sans-serif",
            bold ? SKFontStyleWeight.Bold : SKFontStyleWeight.Medium,
            SKFontStyleWidth.Normal,
            SKFontStyleSlant.Upright) ?? SKTypeface.Default;

        using var font = new SKFont(typeface, fontSize)
        {
            Edging = SKFontEdging.SubpixelAntialias,
            Subpixel = true
        };

        font.GetFontMetrics(out SKFontMetrics metrics);
        float ascent = -metrics.Ascent;
        float descent = metrics.Descent;
        float lineHeight = MathF.Ceiling(ascent + descent + metrics.Leading + 4f);

        const int atlasWidth = 1024;
        const int padding = 6;
        int cellHeight = (int)MathF.Ceiling(lineHeight + padding * 2);

        // First pass: measure and lay out grid positions
        var placements = new List<(char Ch, int X, int Y, int W, int H, float Advance)>();
        int cursorX = padding;
        int cursorY = padding;

        foreach (char ch in charset)
        {
            string s = ch.ToString();
            float adv = font.MeasureText(s, out SKRect bounds);
            int glyphW = (int)MathF.Ceiling(MathF.Max(adv, bounds.Width)) + padding * 2 + 4;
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

            // Crisp cel-drop shadow baked into atlas for readability over neon/rain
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
        return new BitmapFontAtlas(tex, glyphMap, lineHeight, fontSize);
    }

    public Vector2 MeasureString(string text, float scale = 1f)
    {
        if (string.IsNullOrEmpty(text)) return Vector2.Zero;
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
                currentWidth += info.AdvanceX * scale;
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
                    new Vector2(x + info.OffsetX * scale, y + info.OffsetY * scale),
                    info.SourceRect,
                    color,
                    0f,
                    Vector2.Zero,
                    scale,
                    SpriteEffects.None,
                    0f);
            }

            x += info.AdvanceX * scale;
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
