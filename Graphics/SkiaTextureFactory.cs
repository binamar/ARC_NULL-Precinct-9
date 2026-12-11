using System.Runtime.InteropServices;
using Microsoft.Xna.Framework.Graphics;
using SkiaSharp;

namespace ArcNull.Graphics;

public static class SkiaTextureFactory
{
    public static Texture2D CreateTextureFromBitmap(GraphicsDevice graphicsDevice, SKBitmap bitmap)
    {
        if (bitmap.ColorType != SKColorType.Rgba8888 || bitmap.AlphaType != SKAlphaType.Premul)
        {
            using var converted = new SKBitmap(bitmap.Width, bitmap.Height, SKColorType.Rgba8888, SKAlphaType.Premul);
            bitmap.CopyTo(converted, SKColorType.Rgba8888);
            return UploadBitmapBytes(graphicsDevice, converted);
        }

        return UploadBitmapBytes(graphicsDevice, bitmap);
    }

    private static Texture2D UploadBitmapBytes(GraphicsDevice graphicsDevice, SKBitmap bitmap)
    {
        var texture = new Texture2D(graphicsDevice, bitmap.Width, bitmap.Height, false, SurfaceFormat.Color);
        byte[] pixelBytes = new byte[bitmap.ByteCount];
        Marshal.Copy(bitmap.GetPixels(), pixelBytes, 0, pixelBytes.Length);
        texture.SetData(pixelBytes);
        return texture;
    }

    public static SKBitmap CreatePremulBitmap(int width, int height)
    {
        return new SKBitmap(width, height, SKColorType.Rgba8888, SKAlphaType.Premul);
    }

    public static Texture2D CreateSolidPixel(GraphicsDevice graphicsDevice)
    {
        var tex = new Texture2D(graphicsDevice, 1, 1, false, SurfaceFormat.Color);
        tex.SetData(new[] { Microsoft.Xna.Framework.Color.White });
        return tex;
    }

    public static SKPaint CreateInkPaint(float strokeWidth = 3.5f, SKColor? color = null)
    {
        return new SKPaint
        {
            Color = color ?? new SKColor(12, 16, 28),
            IsAntialias = true,
            Style = SKPaintStyle.Stroke,
            StrokeWidth = strokeWidth,
            StrokeCap = SKStrokeCap.Round,
            StrokeJoin = SKStrokeJoin.Round
        };
    }

    public static SKPaint CreateFillPaint(SKColor color)
    {
        return new SKPaint
        {
            Color = color,
            IsAntialias = true,
            Style = SKPaintStyle.Fill
        };
    }

    public static void DrawCelPoly(SKCanvas canvas, SKPoint[] points, SKColor fillColor, SKColor shadowColor, float inkWidth = 3.5f, float shadowOffsetX = 6f, float shadowOffsetY = 6f)
    {
        using var path = new SKPath();
        path.AddPoly(points, close: true);

        using var fillPaint = CreateFillPaint(fillColor);
        canvas.DrawPath(path, fillPaint);

        // Two-tone hard cel-shadow clipped inside polygon
        canvas.Save();
        canvas.ClipPath(path);
        canvas.Translate(shadowOffsetX, shadowOffsetY);
        using var shadowPaint = CreateFillPaint(shadowColor);
        canvas.DrawPath(path, shadowPaint);
        canvas.Restore();

        // Re-fill inner unshadowed region slightly shifted for crisp cel-edge
        canvas.Save();
        canvas.ClipPath(path);
        canvas.Translate(-shadowOffsetX * 0.45f, -shadowOffsetY * 0.45f);
        canvas.DrawPath(path, fillPaint);
        canvas.Restore();

        if (inkWidth > 0f)
        {
            using var inkPaint = CreateInkPaint(inkWidth);
            canvas.DrawPath(path, inkPaint);
        }
    }

    public static void DrawCelRoundedRect(SKCanvas canvas, SKRect rect, float rx, float ry, SKColor fill, SKColor stroke, float strokeWidth = 3f)
    {
        using var fillPaint = CreateFillPaint(fill);
        canvas.DrawRoundRect(rect, rx, ry, fillPaint);

        if (strokeWidth > 0f)
        {
            using var strokePaint = CreateInkPaint(strokeWidth, stroke);
            canvas.DrawRoundRect(rect, rx, ry, strokePaint);
        }
    }
}
