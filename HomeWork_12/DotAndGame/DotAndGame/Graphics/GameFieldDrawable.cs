using DotAndGame.Shared;

namespace DotAndGame.Graphics;

public sealed class GameFieldDrawable : IDrawable
{
    public List<GamePoint> Points { get; } = new();

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        canvas.FillColor = Colors.White;
        canvas.FillRectangle(dirtyRect);

        canvas.StrokeColor = Color.FromArgb("#EDF1F5");
        canvas.StrokeSize = 1;
        for (int x = 24; x < dirtyRect.Width; x += 24)
            canvas.DrawLine(x, 0, x, dirtyRect.Height);
        for (int y = 24; y < dirtyRect.Height; y += 24)
            canvas.DrawLine(0, y, dirtyRect.Width, y);

        foreach (var point in Points)
        {
            canvas.FillColor = Color.FromArgb(point.Color);
            canvas.FillCircle(point.X * dirtyRect.Width, point.Y * dirtyRect.Height, 6);
        }
    }
}
