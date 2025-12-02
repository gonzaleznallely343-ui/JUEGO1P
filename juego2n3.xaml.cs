using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.PlatformConfiguration.TizenSpecific;
using Microsoft.Maui.Dispatching;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Graphics;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace JUEGO1P;

public partial class juego2n3 : ContentPage
{
    // Lock para evitar llamadas concurrentes a TTS
    readonly SemaphoreSlim voiceLock = new(1, 1);
    CancellationTokenSource? ttsCts = null;

    // Timer por pregunta
    IDispatcherTimer? questionTimer;
    int timeLeft;
    const int TIME_PER_QUESTION = 15;
    const int PENALTY_SECONDS_ON_WRONG = 7;

    record Pregunta(string Enunciado, string NumeroMostrar, List<string> Opciones, string Correcta, string Pista = "");

    List<Pregunta> preguntas = new();
    int indice = 0;
    int puntaje = 0;
    int aciertosVisuales = 0;
    double anchoAvatar = double.NaN;
    const int totalPreguntas = 10;

    public juego2n3()
    {
        InitializeComponent();

        // prepara preguntas + timer (no comenzamos la cuenta aún)
        preguntas = GenerarPreguntasNivel3();
        SetupTimer();

        // Lanzamos secuencia inicial: bienvenida -> cargar primera pregunta
        _ = InitSequenceAsync();

        SizeChanged += (s, e) =>
        {
            if (Width > 0)
            {
                anchoAvatar = Math.Max(200, Width - 60);
                _ = PosicionarAvatarInstant(aciertosVisuales);
            }
        };
    }



    // secuencia: decir bienvenida, luego cargar pregunta (y esa comenzará su voz y luego el timer)
    async Task InitSequenceAsync()
    {
        await SpeakAsync("Bienvenido al nivel tres. Ahora las preguntas son más difíciles. Cuando termine la indicación, comienza el tiempo. ¡Suerte!");
        // cargar la primera pregunta (CargarPregunta se encargará de leerla y arrancar el timer)
        CargarPregunta();
    }

    // ---------------------------------------
    //     PREGUNTAS NIVEL 3 (más difíciles)
    // ---------------------------------------
    List<Pregunta> GenerarPreguntasNivel3()
    {
        var l = new List<Pregunta>();

        l.Add(new("¿Cuál es el número mayor?", "",
            new() { "99890", "99909", "99900" }, "99909"));

        l.Add(new("¿Cuál NO es múltiplo de 7?", "",
            new() { "91", "84", "96" }, "96"));

        l.Add(new("¿Cuántas cifras tiene 1500025?", "1500025",
            new() { "6 cifras", "7 cifras", "8 cifras" }, "7 cifras"));

        l.Add(new("¿Cuál número tiene más cifras 0?", "",
            new() { "1002001", "1020200", "1000200" }, "1020200"));

        l.Add(new("Selecciona el MENOR número:", "",
            new() { "540321", "540312", "540231" }, "540231"));

        l.Add(new("¿Cuál es múltiplo de 11?", "",
            new() { "1331", "1442", "1550" }, "1331"));

        l.Add(new("¿Cuál número está más cerca de 100000?", "",
            new() { "99920", "100080", "100150" }, "99920"));

        l.Add(new("¿Cuál NO contiene el dígito 3?", "",
            new() { "10343", "53013", "50199" }, "50199"));

        l.Add(new("¿Cuántas veces aparece el dígito 7 en 771707?", "771707",
            new() { "3 veces", "4 veces", "5 veces" }, "4 veces"));

        l.Add(new("¿Cuál es el menor?", "",
            new() { "89991", "89019", "88999" }, "88999"));

        return l.OrderBy(_ => Guid.NewGuid()).ToList();
    }

    // ---------------------------------------
    //            TIMER
    // ---------------------------------------
    void SetupTimer()
    {
        questionTimer = Dispatcher.CreateTimer();
        questionTimer.Interval = TimeSpan.FromSeconds(1);
        // Hacemos el Tick async para poder await dentro
        questionTimer.Tick += Tick;
    }

    void StartTimer()
    {
        if (questionTimer == null) return;

        timeLeft = TIME_PER_QUESTION;
        MainThread.BeginInvokeOnMainThread(() => LblTiempo3.Text = $"Tiempo: {timeLeft}s");
        questionTimer.Start();
    }

    void StopTimer() => questionTimer?.Stop();

    // tick async: cuando se acaba el tiempo, esperamos a que termine la locución antes de avanzar
    async void Tick(object? sender, EventArgs e)
    {
        timeLeft--;
        MainThread.BeginInvokeOnMainThread(() => LblTiempo3.Text = $"Tiempo: {timeLeft}s");

        if (timeLeft <= 0)
        {
            StopTimer();

            // hablamos "Se acabó el tiempo" y esperamos que acabe la locución
            await SpeakAsync("Se acabó el tiempo");

            // después de que la voz termine, avanzamos
            await AvanzarPorTiempo();
        }
    }

    async Task AvanzarPorTiempo()
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            LblResultado3.Text = "Se acabó el tiempo";
            LblResultado3.TextColor = Colors.Orange;
        });

        await Task.Delay(600);

        indice++;
        if (indice < preguntas.Count)
            CargarPregunta();
        else
            await TerminarNivel();
    }

    // ---------------------------------------
    //              VOZ (TTS) - con cancelación
    // ---------------------------------------
    async Task SpeakAsync(string text)
    {
        await voiceLock.WaitAsync();

        try
        {
            SetButtons(false); // 🔴 Desactivar botones mientras habla

            CancelarVoz();
            ttsCts = new CancellationTokenSource();

            await TextToSpeech.Default.SpeakAsync(text, cancelToken: ttsCts.Token);
        }
        catch { }
        finally
        {
            voiceLock.Release();

            // 🟢 Activar botones cuando termina la voz
            SetButtons(true);

            // 🕒 Y solo después de la voz comienza el tiempo
            StartTimer();
        }
    }

    // Cancela y limpia el token de voz
    void CancelarVoz()
    {
        try
        {
            ttsCts?.Cancel();
            ttsCts?.Dispose();
            ttsCts = null;
        }
        catch { }
    }



    protected override void OnNavigatingFrom(NavigatingFromEventArgs args)
    {
        base.OnNavigatingFrom(args);

        // la única que siempre funciona cuando se presiona la flecha del Shell
        CancelarVoz();
        StopTimer();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        CancelarVoz();
        StopTimer();
    }

    protected override bool OnBackButtonPressed()
    {
        CancelarVoz();
        StopTimer();
        return base.OnBackButtonPressed();
    }
    // ---------------------------------------
    //      REINICIAR (botón)
    // ---------------------------------------
    private void OnReiniciarClicked(object sender, EventArgs e)
    {
        StopTimer();
        CancelarVoz();

        indice = 0;
        puntaje = 0;
        aciertosVisuales = 0;

        ResetProgreso();
        _ = PosicionarAvatarInstant(0);

        CargarPregunta();
    }

    // ---------------------------------------
    //          CARGAR PREGUNTA (lee y luego arranca timer)
    // ---------------------------------------
    async void CargarPregunta()
    {
        if (indice < 0) indice = 0;
        if (indice >= preguntas.Count) indice = preguntas.Count - 1;

        var p = preguntas[indice];

        // DESHABILITO botones desde el inicio
        SetButtons(false);

        MainThread.BeginInvokeOnMainThread(() =>
        {
            LblEnunciado3.Text = p.Enunciado;
            LblNumeroGrande3.Text = p.NumeroMostrar;
            LblInfo3.Text = p.Pista;

            LblResultado3.Text = "";
            LblProgresoMini3.Text = $"Pregunta {indice + 1} / {preguntas.Count}";
            LblPuntaje3.Text = $"Puntaje: {puntaje} / {totalPreguntas}";

            var ops = p.Opciones.OrderBy(_ => Guid.NewGuid()).ToList();
            BtnA3.Text = ops.ElementAtOrDefault(0) ?? "";
            BtnB3.Text = ops.ElementAtOrDefault(1) ?? "";
            BtnC3.Text = ops.ElementAtOrDefault(2) ?? "";
        });

        CancelarVoz();

        string voice = string.IsNullOrWhiteSpace(p.NumeroMostrar)
            ? $"{p.Enunciado}. Opciones: {BtnA3.Text}, {BtnB3.Text} y {BtnC3.Text}."
            : $"{p.Enunciado}. Número {p.NumeroMostrar}. Opciones: {BtnA3.Text}, {BtnB3.Text} y {BtnC3.Text}.";

        // LEE LA PREGUNTA Y ESPERA
        await SpeakAsync(voice);

        // AHORA recién comienza tiempo
        StartTimer();

        // Y recién aquí se habilitan los botones
        SetButtons(true);


    }

    // ---------------------------------------
    //      SELECCIONAR RESPUESTA
    // ---------------------------------------
    async void SeleccionarRespuesta(object sender, EventArgs e)
    {
        // detener timer para evaluar
        StopTimer();

        var btn = (Button)sender;
        string elegido = btn?.Text ?? "";
        var correcta = preguntas[indice].Correcta;

        // deshabilitar botones hasta avanzar
        SetButtons(false);

        if (elegido == correcta)
        {
            // bonificación por rapidez
            int bonus = Math.Max(0, timeLeft / 6);
            puntaje += 1 + bonus;
            aciertosVisuales++;

            MainThread.BeginInvokeOnMainThread(() =>
            {
                LblResultado3.Text = $"✔ Correcto! (+{1 + bonus})";
                LblResultado3.TextColor = Colors.Green;
            });

            // Cancelamos cualquier locución previa y anunciamos
            CancelarVoz();
            await SpeakAsync("Correcto.");

            // marcar progreso y mover avatar
            MarcarProgreso(aciertosVisuales - 1);
            await MoverAvatar(aciertosVisuales - 1);
        }
        else
        {
            // penaliza tiempo y puntaje
            timeLeft = Math.Max(0, timeLeft - PENALTY_SECONDS_ON_WRONG);
            puntaje = Math.Max(0, puntaje - 1);

            MainThread.BeginInvokeOnMainThread(() =>
            {
                LblResultado3.Text = $"✘ Incorrecto — era {correcta}";
                LblResultado3.TextColor = Colors.Red;
            });

            // anunciar incorrecta y decir cuál era la correcta
            CancelarVoz();
            await SpeakAsync($"Incorrecto. La respuesta correcta era {correcta}.");
        }

        MainThread.BeginInvokeOnMainThread(() =>
            LblPuntaje3.Text = $"Puntaje: {puntaje} / {totalPreguntas}");

        // breve pausa visual antes de siguiente
        await Task.Delay(700);

        // siguiente pregunta o terminar
        indice++;
        if (indice < preguntas.Count)
            CargarPregunta();
        else
            await TerminarNivel();

        // reactivar botones (se reactivan en CargarPregunta pero repetimos para seguridad)
        SetButtons(true);
    }

    // ---------------------------------------
    //           FIN DE NIVEL
    // ---------------------------------------
    async Task TerminarNivel()
    {
        StopTimer();
        CancelarVoz();

        await SpeakAsync($"Nivel tres completado. Puntaje {puntaje}.");
        await DisplayAlert("Fin del nivel", $"Puntaje final: {puntaje}", "OK");

        // reiniciar variables para repetir si se quiere
        indice = 0;
        puntaje = 0;
        aciertosVisuales = 0;
        ResetProgreso();
        await PosicionarAvatarInstant(0);
        CargarPregunta();
    }

    void SetButtons(bool enabled)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            BtnA3.IsEnabled = enabled;
            BtnB3.IsEnabled = enabled;
            BtnC3.IsEnabled = enabled;
        });
    }

    // ---------------------------------------
    //       PROGRESO VISUAL (pinta BoxView)
    // ---------------------------------------
    void MarcarProgreso(int i)
    {
        BoxView target = i switch
        {
            0 => P0_3,
            1 => P1_3,
            2 => P2_3,
            3 => P3_3,
            4 => P4_3,
            5 => P5_3,
            6 => P6_3,
            7 => P7_3,
            8 => P8_3,
            9 => P9_3,
            _ => null
        };

        if (target == null) return;

        MainThread.BeginInvokeOnMainThread(() =>
        {
            try { target.Color = Color.FromArgb("#3FC06F"); }
            catch { /* no crítico */ }
        });
    }

    void ResetProgreso()
    {
        var boxes = new[] { P0_3, P1_3, P2_3, P3_3, P4_3, P5_3, P6_3, P7_3, P8_3, P9_3 };

        MainThread.BeginInvokeOnMainThread(() =>
        {
            foreach (var box in boxes)
            {
                try { box.Color = Color.FromArgb("#C9EEFF"); }
                catch { }
            }
        });
    }

    // ---------------------------------------
    //         AVATAR ANIMADO
    // ---------------------------------------
    async Task MoverAvatar(int progress)
    {
        double ancho = anchoAvatar <= 0 ? Math.Max(220, Width - 60) : anchoAvatar;
        double paso = ancho / totalPreguntas;
        double destino = paso * (progress + 0.5);

        destino = Math.Max(0, destino - Avatar3.Width / 2);

        await Avatar3.TranslateTo(destino, 0, 420, Easing.CubicInOut);
    }

    async Task PosicionarAvatarInstant(int progress)
    {
        double ancho = anchoAvatar <= 0 ? Math.Max(220, Width - 60) : anchoAvatar;
        double paso = ancho / totalPreguntas;
        double destino = paso * (progress + 0.5);

        Avatar3.TranslationX = destino;
        await Task.CompletedTask;
    }
}
