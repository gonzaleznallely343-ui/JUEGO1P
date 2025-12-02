using Microsoft.Maui.Graphics;
using System;


namespace JUEGO1P;

public class GameDrawable : IDrawable
{
    public static GameDrawable Instance { get; } = new GameDrawable();

    public const float GridSize = 34f;

    private int? userGX;
    private int? userGY;

    private GameDrawable() { }

    public void SetUserPoint(int gx, int gy)
    {
        userGX = gx;
        userGY = gy;
    }

    public void ClearUserPoint()
    {
        userGX = null;
        userGY = null;
    }

    public void Draw(ICanvas canvas, RectF rect)
    {
        canvas.SaveState();
        canvas.Antialias = true;

        float centerX = rect.Width / 2f;
        float centerY = rect.Height / 2f;
        float grid = GridSize;
        int rango = 5; // nivel 1, eje -5..5

        float left = centerX - rango * grid;
        float right = centerX + rango * grid;
        float top = centerY - rango * grid;
        float bottom = centerY + rango * grid;

        canvas.FillColor = Color.FromArgb("#FFFFFF");
        canvas.FillRectangle(rect);

        // cuadrícula fina
        canvas.StrokeSize = 1f;
        canvas.StrokeColor = Color.FromArgb("#D7C59A");
        for (int i = -rango; i <= rango; i++)
        {
            float x = centerX + i * grid;
            canvas.DrawLine(x, top, x, bottom);

            float y = centerY - i * grid;
            canvas.DrawLine(left, y, right, y);
        }

        // ejes gruesos
        canvas.StrokeSize = 3f;
        canvas.StrokeColor = Colors.Black;
        canvas.DrawLine(centerX, top, centerX, bottom);
        canvas.DrawLine(left, centerY, right, centerY);

        // numeración
        canvas.FontColor = Colors.Black;
        canvas.FontSize = 14f;

        for (int i = -rango; i <= rango; i++)
        {
            if (i == 0) continue;

            float xPos = centerX + i * grid;
            float yPosBelow = centerY + 14 + 6;
            canvas.DrawString(i.ToString(), xPos, yPosBelow, HorizontalAlignment.Center);

            float xPosRight = centerX + 6;
            float yPos = centerY - i * grid + 7;
            canvas.DrawString(i.ToString(), xPosRight, yPos, HorizontalAlignment.Left);
        }

        // punto del usuario
        if (userGX.HasValue && userGY.HasValue)
        {
            float px = centerX + userGX.Value * grid;
            float py = centerY - userGY.Value * grid;

            canvas.FillColor = Colors.MediumPurple;
            canvas.FillCircle(px, py, 9);

            canvas.StrokeColor = Colors.DarkSlateBlue;
            canvas.StrokeSize = 2.2f;
            canvas.DrawCircle(px, py, 9);
        }

        canvas.RestoreState();
    }
}