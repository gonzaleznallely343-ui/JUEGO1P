using Microsoft.Maui.Controls;
using Microsoft.Maui.Dispatching;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace JUEGO1P;

public partial class NewPage1 : ContentPage
{
    const int totalRounds = 8;
    const int timePerRoundSecondsDefault = 30;

    int rondaActual = 0;
    int aciertos = 0;
    int objetivoX, objetivoY;

    Random rnd = new();
    bool juegoActivo = false;
    bool avanzandoRonda = false;

    CancellationTokenSource? roundCts;
    SemaphoreSlim voiceLock = new(1, 1);

    class RoundResult
    {
        public int ObjetivoX;
        public int ObjetivoY;
        public int RespuestaX;
        public int RespuestaY;
        public bool Correct;
    }

    List<RoundResult> resultados = new();

    public NewPage1()
    {
        InitializeComponent();
        headerSemicircle.Drawable = new HeaderDrawable();
        gameCanvas.Drawable = GameDrawable.Instance;

        lblPuntaje.Text = "Puntaje: 0/12";
        lblTiempo.Text = "Tiempo: 0:00";

        _ = SpeakAsync("Bienvenido al nivel uno. Presione iniciar para comenzar.");
    }

    private async void OnIniciarClicked(object sender, EventArgs e)
    {
        btnIniciar.IsVisible = false;

        rondaActual = 0;
        aciertos = 0;
        resultados.Clear();
        juegoActivo = true;

        await IniciarSiguienteRonda();
    }

    private async Task IniciarSiguienteRonda()
    {
        if (avanzandoRonda) return;
        avanzandoRonda = true;

        roundCts?.Cancel();

        if (rondaActual >= totalRounds)
        {
            juegoActivo = false;
            await SpeakAsync($"Nivel terminado. Aciertos {aciertos} de {totalRounds}");

            lblRondaGrande.Text = "✅ Finalizado";
            btnIniciar.Text = "REINTENTAR";
            btnIniciar.IsVisible = true;

            MostrarResultadosFinales();
            avanzandoRonda = false;
            return;
        }

        rondaActual++;

        // Nivel 1: solo -5, 0, 5
        int[] valores = { -5, 0, 5 };
        objetivoX = valores[rnd.Next(valores.Length)];
        objetivoY = valores[rnd.Next(valores.Length)];

        lblRondaGrande.Text = $"Ronda {rondaActual}";
        lblInstruccionHeader.Text = $"Encuentra el punto ({objetivoX},{objetivoY})";
        lblPuntaje.Text = $"Puntaje: {aciertos}/{totalRounds}";

        gameCanvas.Invalidate();

        await SpeakAsync($"Ronda {rondaActual}. Encuentra el punto {objetivoX}, {objetivoY}");

        roundCts = new CancellationTokenSource();
        _ = EjecutarCuentaAtras(timePerRoundSecondsDefault, roundCts.Token);

        avanzandoRonda = false;
    }

    private async Task EjecutarCuentaAtras(int segundos, CancellationToken token)
    {
        try
        {
            for (int s = segundos; s >= 0; s--)
            {
                MainThread.BeginInvokeOnMainThread(() =>
                    lblTiempo.Text = $"0:{s:D2}"
                );

                await Task.Delay(1000, token);
            }

            if (!token.IsCancellationRequested && juegoActivo)
            {
                aciertos = Math.Max(0, aciertos - 1);
                await SpeakAsync("Se acabó el tiempo");

                await IniciarSiguienteRonda();
            }
        }
        catch { }
    }

    private async void OnCanvasTapped(object sender, TappedEventArgs e)
    {
        if (!juegoActivo || avanzandoRonda) return;

        roundCts?.Cancel();

        var p = e.GetPosition(gameCanvas);
        if (p == null) return;

        float grid = GameDrawable.GridSize;
        int userX = (int)Math.Round((p.Value.X - gameCanvas.Width / 2) / grid);
        int userY = (int)Math.Round((gameCanvas.Height / 2 - p.Value.Y) / grid);

        GameDrawable.Instance.SetUserPoint(userX, userY);
        gameCanvas.Invalidate();

        bool acierto = userX == objetivoX && userY == objetivoY;

        if (acierto)
        {
            aciertos++;
            await SpeakAsync("Correcto");
        }
        else
        {
            aciertos = Math.Max(0, aciertos - 1);
            await SpeakAsync("Incorrecto");
        }

        resultados.Add(new RoundResult
        {
            ObjetivoX = objetivoX,
            ObjetivoY = objetivoY,
            RespuestaX = userX,
            RespuestaY = userY,
            Correct = acierto
        });

        GameDrawable.Instance.ClearUserPoint();

        await IniciarSiguienteRonda();
    }
    CancellationTokenSource? ttsCts = null;

    private async Task SpeakAsync(string texto)
    {
        await voiceLock.WaitAsync();
        try
        {
            ttsCts?.Cancel();
            ttsCts = new CancellationTokenSource();

            await TextToSpeech.Default.SpeakAsync(texto, cancelToken: ttsCts.Token);
        }
        catch (OperationCanceledException)
        {
            // Ignorar, se cancela cuando el usuario sale
        }
        finally
        {
            voiceLock.Release();
        }
    }
    protected override void OnDisappearing()
    {
        base.OnDisappearing();

        // Cancela cuenta regresiva
        roundCts?.Cancel();

        // Cancela la voz
        ttsCts?.Cancel();

        juegoActivo = false;
    }
    private void MostrarResultadosFinales()
    {
        resultsStack.IsVisible = true;
        resultsStack.Children.Clear();

        resultsStack.Children.Add(new Label
        {
            Text = $"Puntaje final: {aciertos}/{totalRounds}",
            FontSize = 20,
            FontAttributes = FontAttributes.Bold,
            HorizontalOptions = LayoutOptions.Center
        });

        var header = new Grid
        {
            ColumnDefinitions =
        {
            new ColumnDefinition { Width = GridLength.Star },
            new ColumnDefinition { Width = GridLength.Star },
            new ColumnDefinition { Width = GridLength.Auto }
        },
            Margin = new Thickness(0, 10, 0, 5)
        };

        var colorTitulo = Microsoft.Maui.Graphics.Color.FromArgb("#8B5A2B");

        header.Add(new Label
        {
            Text = "PUNTOS",
            FontAttributes = FontAttributes.Bold,
            TextColor = colorTitulo,
            HorizontalOptions = LayoutOptions.Center
        }, 0, 0);

        header.Add(new Label
        {
            Text = "TU RESPUESTA",
            FontAttributes = FontAttributes.Bold,
            TextColor = colorTitulo,
            HorizontalOptions = LayoutOptions.Center
        }, 1, 0);

        header.Add(new Label
        {
            Text = "✔",
            FontAttributes = FontAttributes.Bold,
            TextColor = colorTitulo,
            HorizontalOptions = LayoutOptions.Center
        }, 2, 0);

        resultsStack.Children.Add(header);

        foreach (var r in resultados)
        {
            var fila = new Grid
            {
                ColumnDefinitions =
            {
                new ColumnDefinition { Width = GridLength.Star },
                new ColumnDefinition { Width = GridLength.Star },
                new ColumnDefinition { Width = GridLength.Auto }
            },
                Padding = new Thickness(0, 4)
            };

            string objetivo = $"({r.ObjetivoX},{r.ObjetivoY})";
            string respuesta = r.RespuestaX == int.MinValue
                ? "—"
                : $"({r.RespuestaX},{r.RespuestaY})";

            fila.Add(new Label
            {
                Text = objetivo,
                TextColor = Microsoft.Maui.Graphics.Colors.Black,
                HorizontalOptions = LayoutOptions.Center
            }, 0, 0);

            fila.Add(new Label
            {
                Text = respuesta,
                TextColor = Microsoft.Maui.Graphics.Colors.Black,
                HorizontalOptions = LayoutOptions.Center
            }, 1, 0);

            fila.Add(new Label
            {
                Text = r.Correct ? "✅" : "❌",
                FontSize = 18
            }, 2, 0);

            resultsStack.Children.Add(fila);
        }
    }

    class HeaderDrawable : IDrawable
    {
        public void Draw(Microsoft.Maui.Graphics.ICanvas c, Microsoft.Maui.Graphics.RectF r)
        {
            c.FillColor = Microsoft.Maui.Graphics.Color.FromArgb("#FFDF8E");
            c.FillRectangle(r);
        }
    }
}