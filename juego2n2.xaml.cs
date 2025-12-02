using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;
using Microsoft.Maui.Dispatching;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace JUEGO1P;

public partial class juego2n2 : ContentPage
{
    // VOZ
    readonly SemaphoreSlim voiceLock = new(1, 1);
    CancellationTokenSource? ttsCts = null;

    // Temporizador por pregunta
    IDispatcherTimer? questionTimer;
    int timeLeft;
    const int TIME_PER_QUESTION = 30; // segundos (ajustable)
    const int PENALTY_SECONDS_ON_WRONG = 5;

    record Pregunta(string Enunciado, string NumeroMostrar, List<string> Opciones, string RespuestaCorrecta, string Pista = "");

    List<Pregunta> preguntas = new();
    int indice = 0;
    int puntaje = 0;
    int aciertosVisuales = 0;
    const int totalPreguntas = 10;

    double availableWidthForAvatar = double.NaN;

    public juego2n2()
    {
        InitializeComponent();

        // NO iniciar timer aquí — lo haremos después de la locución de cada pregunta
        preguntas = GenerarPreguntasDificiles();

        indice = 0;
        puntaje = 0;
        aciertosVisuales = 0;

        SetupTimer();

        // En lugar de hablar y cargar al mismo tiempo: leemos bienvenida y luego cargamos la primera pregunta
        _ = InitSequenceAsync();

        SizeChanged += (s, e) =>
        {
            if (this.Width > 0)
            {
                availableWidthForAvatar = Math.Max(200, this.Width - 60);
                _ = PosicionarAvatarInstant(aciertosVisuales);
            }
        };
    }

    // secuencia inicial: bienvenida, luego cargar pregunta (la pregunta se leerá y luego arrancará el timer)
    async Task InitSequenceAsync()
    {
        // hablar bienvenida (no arranca timer aquí)
        await SpeakAsync("Bienvenido al nivel dos. Tienes tiempo limitado por pregunta. Responde rápido para obtener bonus.");
        // cargar primera pregunta (CargarPregunta hará la lectura y luego empezará el timer)
        CargarPregunta();
    }

    List<Pregunta> GenerarPreguntasDificiles()
    {
        // Nivel 2: números más grandes, opciones cercanas, comparaciones
        var list = new List<Pregunta>();

        list.Add(new("¿Cuántas cifras tiene el número 789?", "789",
            new List<string> { "2 cifras", "3 cifras", "4 cifras" }, "3 cifras",
            "Tres cifras: 100..999."));

        list.Add(new("¿Cuál es el menor?", "",
            new List<string> { "1200", "1020", "2001" }, "1020",
            "Compara dígito por dígito."));

        list.Add(new("¿Cuál de estos tiene 4 cifras?", "",
            new List<string> { "999", "1000", "9999" }, "1000",
            "Cuatro cifras empiezan en 1000."));

        list.Add(new("¿Cuál es potencia de 10?", "",
            new List<string> { "10000", "1001", "1000" }, "1000",
            "Potencias de 10: 1 seguido de ceros."));

        list.Add(new("¿Cuántas cifras tiene 12045?", "12045",
            new List<string> { "4 cifras", "5 cifras", "6 cifras" }, "5 cifras",
            "Cinco cifras: 10000..99999."));

        list.Add(new("Selecciona el número que NO contiene el dígito 0", "",
            new List<string> { "10203", "11111", "12000" }, "11111"));

        list.Add(new("¿Cuál es el mayor?", "",
            new List<string> { "45000", "4500", "450000" }, "450000",
            "Mayor tiene más cifras o empieza con mayor dígito."));

        list.Add(new("¿Cuál es el menor entre estos?", "",
            new List<string> { "2300", "2030", "3200" }, "2030"));

        list.Add(new("¿Cuántas cifras tiene 99999?", "99999",
            new List<string> { "4 cifras", "6 cifras", "5 cifras" }, "5 cifras"));

        list.Add(new("¿Cuál es una potencia de 10?", "",
            new List<string> { "5000", "10000", "9999" }, "10000"));

        // puedes mezclar o ampliar
        return list.Take(totalPreguntas).OrderBy(_ => Guid.NewGuid()).ToList();
    }

    void SetupTimer()
    {
        questionTimer = Dispatcher.CreateTimer();
        questionTimer.Interval = TimeSpan.FromSeconds(1);
        questionTimer.Tick += QuestionTimer_Tick;
    }

    void StartTimer()
    {
        if (questionTimer == null) return;

        timeLeft = TIME_PER_QUESTION;
        // Actualizar UI en el hilo principal por seguridad
        MainThread.BeginInvokeOnMainThread(() => LblTiempo.Text = $"Tiempo: {timeLeft}s");
        questionTimer?.Start();
    }

    void StopTimer()
    {
        questionTimer?.Stop();
    }

    async void QuestionTimer_Tick(object? sender, EventArgs e)
    {
        timeLeft--;
        MainThread.BeginInvokeOnMainThread(() => LblTiempo.Text = $"Tiempo: {timeLeft}s");

        if (timeLeft <= 0)
        {
            // parar timer de inmediato
            questionTimer?.Stop();

            // hablar y esperar a que termine la locución ANTES de avanzar
            await SpeakAsync("Se acabó el tiempo");

            // pequeña pausa visual y avanzar
            await Task.Delay(300);
            await AvanzarPreguntaPorTiempo();
        }
    }

    async Task AvanzarPreguntaPorTiempo()
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            LblResultado.Text = "Se acabó el tiempo";
            LblResultado.TextColor = Colors.Orange;
        });

        await Task.Delay(600);

        indice++;
        if (indice < preguntas.Count)
            CargarPregunta();
        else
            await TerminarNivel();
    }

    // ==========================================
    //             *** FUNCIÓN DE VOZ ***
    // ------------------------------------------
    // Esta versión SOLO habla, no manipula directamente botones ni timers.
    // El control de habilitar/deshabilitar botones y cuándo iniciar timer lo hacemos desde CargarPregunta / SeleccionarRespuesta.
    // ==========================================
    private async Task SpeakAsync(string texto)
    {
        await voiceLock.WaitAsync();
        try
        {
            // cancelar locución previa
            ttsCts?.Cancel();
            ttsCts?.Dispose();
            ttsCts = new CancellationTokenSource();

            await TextToSpeech.Default.SpeakAsync(texto, cancelToken: ttsCts.Token);
        }
        catch (OperationCanceledException)
        {
            // fue cancelado: OK
        }
        catch
        {
            // ignorar errores de TTS para que no rompan el flujo
        }
        finally
        {
            voiceLock.Release();
        }
    }

    // Cancelar y limpiar TTS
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

    // Cancelar voz y timer al salir de la página (flecha de navegación)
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
    // ==========================================
    //             CARGAR PREGUNTA
    // ==========================================
    async void CargarPregunta()
    {
        if (indice < 0) indice = 0;
        if (indice >= preguntas.Count) indice = preguntas.Count - 1;

        var p = preguntas[indice];

        // bloquear la interacción desde el inicio hasta que la locución termine
        SetButtonsEnabled(false);

        // actualizar UI (en main thread por seguridad)
        MainThread.BeginInvokeOnMainThread(() =>
        {
            LblEnunciado.Text = p.Enunciado;
            LblNumeroGrande.Text = p.NumeroMostrar;
            LblInfo.Text = p.Pista;

            var opciones = p.Opciones.OrderBy(x => Guid.NewGuid()).ToList();
            BtnA.Text = opciones.ElementAtOrDefault(0) ?? "";
            BtnB.Text = opciones.ElementAtOrDefault(1) ?? "";
            BtnC.Text = opciones.ElementAtOrDefault(2) ?? "";

            LblResultado.Text = "";
            LblProgresoMini.Text = $"Pregunta {indice + 1} / {preguntas.Count}";
            LblPuntaje.Text = $"Puntaje: {puntaje} / {totalPreguntas}";
        });

        // cancelar locución previa (si hay) y hablar la pregunta + opciones
        CancelarVoz();
        string texto = p.NumeroMostrar == ""
            ? $"{p.Enunciado}. Las opciones son: {BtnA.Text}, {BtnB.Text}, o {BtnC.Text}."
            : $"{p.Enunciado}. El número mostrado es {p.NumeroMostrar}. Las opciones son: {BtnA.Text}, {BtnB.Text}, o {BtnC.Text}.";

        // hablamos y esperamos que termine
        await SpeakAsync(texto);

        // una vez terminó la voz, iniciamos el timer y habilitamos botones
        StartTimer();
        SetButtonsEnabled(true);
    }

    async void SeleccionarRespuesta(object sender, EventArgs e)
    {
        // detener timer para evaluar
        StopTimer();

        var btn = (Button)sender;
        string respuesta = btn?.Text ?? "";
        var correcta = preguntas[indice].RespuestaCorrecta;

        // bloquear botones hasta que terminemos la evaluación
        SetButtonsEnabled(false);

        if (respuesta == correcta)
        {
            // bonificación por rapidez: puntos extra si queda tiempo
            int bonus = Math.Max(0, timeLeft / 5); // 0..3 bonus
            puntaje += 1 + bonus;
            aciertosVisuales++;

            MainThread.BeginInvokeOnMainThread(() =>
            {
                LblResultado.Text = $"✔ Correcto! (+{1 + bonus})";
                LblResultado.TextColor = Colors.Green;
                LblPuntaje.Text = $"Puntaje: {puntaje} / {totalPreguntas}";
            });

            // cancelar locución previa y anunciar
            CancelarVoz();
            await SpeakAsync("Muy bien, correcto");

            MarcarProgreso(aciertosVisuales - 1);
            await AvanzarAvatar(aciertosVisuales - 1);
        }
        else
        {
            // penaliza tiempo y reduce puntaje levemente
            timeLeft = Math.Max(0, timeLeft - PENALTY_SECONDS_ON_WRONG);

            puntaje = Math.Max(0, puntaje - 1);

            MainThread.BeginInvokeOnMainThread(() =>
            {
                LblResultado.Text = $"✘ Incorrecto — la respuesta era: {correcta}";
                LblResultado.TextColor = Colors.Red;
                LblPuntaje.Text = $"Puntaje: {puntaje} / {totalPreguntas}";
            });

            // cancelar locución previa y anunciar la corrección
            CancelarVoz();
            await SpeakAsync($"Incorrecto. La respuesta correcta era {correcta}.");
        }

        // breve pausa visual
        await Task.Delay(700);

        // siguiente
        indice++;
        if (indice < preguntas.Count)
        {
            CargarPregunta();
        }
        else
        {
            await TerminarNivel();
        }

        // Nota: CargarPregunta volverá a habilitar botones cuando corresponda
    }

    async Task TerminarNivel()
    {
        StopTimer();
        CancelarVoz();

        await SpeakAsync($"Nivel completado. Puntaje {puntaje} puntos.");
        await DisplayAlert("Nivel completado", $"Terminado. Puntaje: {puntaje}", "OK");

        // reiniciar para repetir
        indice = 0;
        puntaje = 0;
        aciertosVisuales = 0;
        ResetProgreso();
        await PosicionarAvatarInstant(0);
        CargarPregunta();
    }

    void SetButtonsEnabled(bool enabled)
    {
        // actualizar en hilo UI por seguridad
        MainThread.BeginInvokeOnMainThread(() =>
        {
            BtnA.IsEnabled = enabled;
            BtnB.IsEnabled = enabled;
            BtnC.IsEnabled = enabled;
        });
    }

    void MarcarProgreso(int index)
    {
        BoxView target = index switch
        {
            0 => P0,
            1 => P1,
            2 => P2,
            3 => P3,
            4 => P4,
            5 => P5,
            6 => P6,
            7 => P7,
            8 => P8,
            9 => P9,
            _ => null
        };

        if (target != null)
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                target.Color = Color.FromArgb("#3FC06F");
            });
        }
    }

    void ResetProgreso()
    {
        foreach (var child in new[] { P0, P1, P2, P3, P4, P5, P6, P7, P8, P9 })
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                child.Color = Color.FromArgb("#D9F3FF"); // color base celeste suave
            });
        }
    }

    async Task AvanzarAvatar(int progressIndex)
    {
        double width = availableWidthForAvatar <= 0 ? Math.Max(220, this.Width - 60) : availableWidthForAvatar;

        double paso = width / totalPreguntas;
        double destinoX = paso * (progressIndex + 0.5);

        destinoX = Math.Max(0, destinoX - Avatar.Width / 2);

        await Avatar.TranslateTo(destinoX, 0, 420, Easing.CubicInOut);
    }

    async Task PosicionarAvatarInstant(int progressIndex)
    {
        double width = availableWidthForAvatar <= 0 ? Math.Max(220, this.Width - 60) : availableWidthForAvatar;

        double paso = width / totalPreguntas;
        double destinoX = paso * (progressIndex + 0.5);

        destinoX = Math.Max(0, destinoX - Avatar.Width / 2);

        Avatar.TranslationX = destinoX;
        await Task.CompletedTask;
    }

    async void OnReiniciarClicked(object sender, EventArgs e)
    {
        bool ok = await DisplayAlert("Reiniciar", "¿Quieres reiniciar el nivel?", "Sí", "No");
        if (!ok) return;

        StopTimer();
        CancelarVoz();

        indice = 0;
        puntaje = 0;
        aciertosVisuales = 0;
        ResetProgreso();
        await PosicionarAvatarInstant(0);
        CargarPregunta();
        LblPuntaje.Text = $"Puntaje: {puntaje} / {totalPreguntas}";
    }
}