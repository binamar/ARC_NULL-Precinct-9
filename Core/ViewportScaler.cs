using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ArcNull.Core;

public sealed class ViewportScaler
{
    public const int VirtualWidth = 1920;
    public const int VirtualHeight = 1080;

    public Rectangle DestinationRect { get; private set; }
    public float Scale { get; private set; } = 1f;
    public Matrix TransformMatrix { get; private set; } = Matrix.Identity;

    // Safe area padding in virtual 1920x1080 units for rounded corners / camera cutouts
    public int SafeMarginX { get; private set; } = 36;
    public int SafeMarginY { get; private set; } = 18;

    public void Update(GraphicsDevice graphicsDevice)
    {
        int backBufferWidth = graphicsDevice.PresentationParameters.BackBufferWidth;
        int backBufferHeight = graphicsDevice.PresentationParameters.BackBufferHeight;

        if (backBufferWidth <= 0 || backBufferHeight <= 0)
        {
            DestinationRect = new Rectangle(0, 0, VirtualWidth, VirtualHeight);
            Scale = 1f;
            TransformMatrix = Matrix.Identity;
            return;
        }

        float scaleX = (float)backBufferWidth / VirtualWidth;
        float scaleY = (float)backBufferHeight / VirtualHeight;
        Scale = MathF.Min(scaleX, scaleY);

        int renderWidth = (int)MathF.Round(VirtualWidth * Scale);
        int renderHeight = (int)MathF.Round(VirtualHeight * Scale);
        int offsetX = (backBufferWidth - renderWidth) / 2;
        int offsetY = (backBufferHeight - renderHeight) / 2;

        DestinationRect = new Rectangle(offsetX, offsetY, renderWidth, renderHeight);
        TransformMatrix = Matrix.CreateScale(Scale, Scale, 1f) *
                          Matrix.CreateTranslation(offsetX, offsetY, 0f);
    }

    public Vector2 ScreenToVirtual(Vector2 screenPosition)
    {
        if (Scale <= 0.0001f) return Vector2.Zero;
        return new Vector2(
            (screenPosition.X - DestinationRect.X) / Scale,
            (screenPosition.Y - DestinationRect.Y) / Scale);
    }
}
