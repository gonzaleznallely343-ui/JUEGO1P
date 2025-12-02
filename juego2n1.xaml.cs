using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;
using Microsoft.Maui.Dispatching;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace JUEGO1P;

public partial class juego2n1 : ContentPage
{
    SemaphoreSlim voiceLock = new(1, 1);
    CancellationTokenSource? ttsCts = null;

    record Pregunta(string Enunciado, string NumeroMostrar, List<string> Opciones, string RespuestaCorrecta, string Pista = "");

    List<Pregunta> preguntas;
    int indice = 0;
    int puntaje = 0;
    int aciertosVisuales = 0;
    const int totalPreguntas = 10;

    double availableWidthForAvatar = double.NaN;

    public juego2n1()
    {
        InitializeComponent();

        preguntas = GenerarPreguntas();

        indice = 0;
        puntaje = 0;
        aciertosVisuales = 0;

        // botones deshabilitados hasta terminar bienvenida
        SetButtonsEnabled(false);

        // secuencia inicial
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

    async Task InitSequenceAsync()
    {
        await SpeakAsync("Bienvenido al nivel uno. Selecciona la respuesta correcta cuando termine de hablar.");
        CargarPregunta();
    }

    List<Pregunta> GenerarPreguntas()
    {
        var list = new List<Pregunta>();

        list.Add(new Pregunta(
            "¿Cuántas cifras tiene el número 7?",
            "7",
            new List<string> { "1 cifra", "2 cifras", "3 cifras" },
            "1 cifra",
            "Los números del 0 al 9 tienen 1 cifra."
        ));

        list.Add(new Pregunta(
            "¿Cuántas cifras tiene el número 45?",
            "45",
            new List<string> { "1 cifra", "2 cifras", "4 cifras" },
            "2 cifras",
            "Dos cifras son 10 hasta 99."
        ));

        list.Add(new Pregunta(
            "¿Cuál de estos tiene 3 cifras?",
            "",
            new List<string> { "999", "10000", "45" },
            "999",
            "Tres cifras: 100 hasta 999."
        ));

        list.Add(new Pregunta(
            "¿Cuál tiene 5 cifras?",
            "",
            new List<string> { "12345", "6789", "900" },
            "12345"
        ));

        list.Add(new Pregunta(
            "¿Cuál es un número de 6 cifras?",
            "",
            new List<string> { "100000", "99999", "50000" },
            "100000"
        ));

        list.Add(new Pregunta(
            "Selecciona el menor:",
            "",
            new List<string> { "45000", "450", "450000" },
            "450"
        ));

        list.Add(new Pregunta(
            "¿Cuál tiene 2 cifras?",
            "",
            new List<string> { "9", "10", "100" },
            "10"
        ));

        list.Add(new Pregunta(
            "Escoge el número que tiene 4 cifras",
            "",
            new List<string> { "999", "1000", "10000" },
            "1000"
        ));

        list.Add(new Pregunta(
            "¿Cuál de estos NO contiene el dígito 0?",
            "",
            new List<string> { "1020", "1111", "1200" },
            "1111"
        ));

        list.Add(new Pregunta(
            "¿Cuál de estos es una potencia de 10?",
            "",
            new List<string> { "1000", "101", "1100" },
            "1000"
        ));

        return list.Take(totalPreguntas).ToList();
    }

    // ==========================================
    //       CONTROL DE VOZ
    // ==========================================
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
        }
        finally
        {
            voiceLock.Release();
        }
    }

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

    // DETENER VOZ al usar la flecha Shell
    protected override void OnNavigatingFrom(NavigatingFromEventArgs args)
    {
        base.OnNavigatingFrom(args);
        CancelarVoz();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        CancelarVoz();
    }

    protected override bool OnBackButtonPressed()
    {
        CancelarVoz();
        return base.OnBackButtonPressed();
    }

    // ==========================================

    async void CargarPregunta()
    {
        var p = preguntas[indice];

        LblEnunciado.Text = p.Enunciado;
        LblNumeroGrande.Text = p.NumeroMostrar;
        LblInfo.Text = p.Pista;

        var opciones = p.Opciones.OrderBy(x => Guid.NewGuid()).ToList();

        BtnA.Text = opciones[0];
        BtnB.Text = opciones[1];
        BtnC.Text = opciones[2];

        LblResultado.Text = "";
        LblProgresoMini.Text = $"Pregunta {indice + 1} / {preguntas.Count}";

        // bloquear botones
        SetButtonsEnabled(false);

        string texto = p.NumeroMostrar == ""
            ? $"{p.Enunciado}. Las opciones son: {BtnA.Text}, {BtnB.Text}, o {BtnC.Text}."
            : $"{p.Enunciado}. El número mostrado es {p.NumeroMostrar}. Las opciones son: {BtnA.Text}, {BtnB.Text}, o {BtnC.Text}.";

        await SpeakAsync(texto);

        // ahora sí dejar seleccionar
        SetButtonsEnabled(true);
    }

    async void SeleccionarRespuesta(object sender, EventArgs e)
    {
        var btn = (Button)sender;
        string respuesta = btn.Text;
        var correcta = preguntas[indice].RespuestaCorrecta;

        // no permitir clicks mientras habla
        SetButtonsEnabled(false);

        if (respuesta == correcta)
        {
            puntaje++;
            aciertosVisuales++;

            LblResultado.Text = "✔ Correcto";
            LblResultado.TextColor = Colors.Green;

            await SpeakAsync("Correcto.");

            LblPuntaje.Text = $"Puntaje: {puntaje} / {totalPreguntas}";

            MarcarProgreso(aciertosVisuales - 1);
            await AvanzarAvatar(aciertosVisuales - 1);
        }
        else
        {
            LblResultado.Text = $"✘ Incorrecto — la respuesta correcta era: {correcta}";
            LblResultado.TextColor = Colors.Red;

            await SpeakAsync($"Incorrecto. La respuesta correcta era {correcta}.");
        }

        await Task.Delay(600);

        indice++;

        if (indice < preguntas.Count)
        {
            CargarPregunta();
        }
        else
        {
            await SpeakAsync($"Nivel completado. Puntaje {puntaje} de {totalPreguntas}.");

            await DisplayAlert("Nivel completado", $"Terminado. Puntaje: {puntaje} / {totalPreguntas}", "OK");

            indice = 0;
            puntaje = 0;
            aciertosVisuales = 0;

            ResetProgreso();
            await PosicionarAvatarInstant(0);
            CargarPregunta();
            LblPuntaje.Text = $"Puntaje: {puntaje} / {totalPreguntas}";
        }
    }

    void SetButtonsEnabled(bool enabled)
    {
        BtnA.IsEnabled = enabled;
        BtnB.IsEnabled = enabled;
        BtnC.IsEnabled = enabled;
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
            target.Color = Color.FromArgb("#3FC06F");
    }

    void ResetProgreso()
    {
        foreach (var child in new[] { P0, P1, P2, P3, P4, P5, P6, P7, P8, P9 })
            child.Color = Color.FromArgb("#E6E6F9");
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

        indice = 0;
        puntaje = 0;
        aciertosVisuales = 0;
        ResetProgreso();
        await PosicionarAvatarInstant(0);
        CargarPregunta();
        LblPuntaje.Text = $"Puntaje: {puntaje} / {totalPreguntas}";
    }
}