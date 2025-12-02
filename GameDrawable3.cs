using Microsoft.Maui.Graphics;
using System;
namespace JUEGO1P;

public class GameDrawable3 : IDrawable
{
    public static GameDrawable3 Instance { get; } = new GameDrawable3();

    // ---------- SOLO CAMBIÉ ESTOS VALORES PARA NIVEL 3 ----------
    public const float GridSize = 18f; // antes 28f -> cuadritos más pequeños
    // ----------------------------------------------------------------

    private int? userGX;
    private int? userGY;

    // Señuelos
    private List<(int, int)> decoys = new();

    private GameDrawable3() { }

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

    public void SetDecoys(List<(int, int)> newDecoys)
    {
        decoys = newDecoys ?? new List<(int, int)>();
    }

    public bool IsDecoy(int gx, int gy)
    {
        return decoys.Exists(d => d.Item1 == gx && d.Item2 == gy);
    }

    public void Draw(ICanvas canvas, RectF rect)
    {
        canvas.SaveState();
        canvas.Antialias = true;

        // centro
        float centerX = rect.Width / 2f;
        float centerY = rect.Height / 2f;
        float grid = GridSize;
        int rango = 10; // antes 7 -> ahora -10..10

        // límites de zona centrada
        float left = centerX - rango * grid;
        float right = centerX + rango * grid;
        float top = centerY - rango * grid;
        float bottom = centerY + rango * grid;

        // FONDO (ligero, para que resalte)
        canvas.FillColor = Color.FromArgb("#FFFFFF");
        canvas.FillRectangle(rect);

        // CUADRÍCULA fina
        canvas.StrokeSize = 1f;
        canvas.StrokeColor = Color.FromArgb("#D7C59A");
        for (int i = -rango; i <= rango; i++)
        {
            float x = centerX + i * grid;
            canvas.DrawLine(x, top, x, bottom);
        }

        for (int i = -rango; i <= rango; i++)
        {
            float y = centerY - i * grid;
            canvas.DrawLine(left, y, right, y);
        }

        // EJES gruesos
        canvas.StrokeSize = 3f;
        canvas.StrokeColor = Colors.Black;
        canvas.DrawLine(centerX, top, centerX, bottom);   // eje Y
        canvas.DrawLine(left, centerY, right, centerY);   // eje X

        // NUMERACIÓN (-10..10, excluyendo 0)
        canvas.FontColor = Colors.Black;

        float fontSize = 12f;   // reducido para que quepan números
        canvas.FontSize = fontSize;

        for (int i = -rango; i <= rango; i++)
        {
            if (i == 0) continue;

            // Eje X (números abajo)
            float xPos = centerX + i * grid;
            float yPosBelow = centerY + fontSize + 6;
            canvas.DrawString(i.ToString(), xPos, yPosBelow, HorizontalAlignment.Center);

            // Eje Y (números a la derecha)
            float xPosRight = centerX + 6;
            float yPos = centerY - i * grid + (fontSize / 2f);
            canvas.DrawString(i.ToString(), xPosRight, yPos, HorizontalAlignment.Left);
        }

        // SEÑUELOS (estéticos)
        foreach (var d in decoys)
        {
            float px = centerX + d.Item1 * grid;
            float py = centerY - d.Item2 * grid;
            canvas.FillColor = Color.FromArgb("#FFDFAE");
            canvas.FillCircle(px, py, 7);
            canvas.StrokeColor = Color.FromArgb("#D2A74E");
            canvas.StrokeSize = 1f;
            canvas.DrawCircle(px, py, 7);
        }

        // PUNTO DEL USUARIO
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