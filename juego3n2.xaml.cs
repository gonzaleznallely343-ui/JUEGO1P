using Microsoft.Maui.Controls;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Graphics;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Timers;
using Microsoft.Maui.Dispatching;



namespace JUEGO1P;

public partial class juego3n2 : ContentPage
{
    CancellationTokenSource? ttsCts = null;
    SemaphoreSlim voiceLock = new(1, 1);

    Frame tarjetaArrastrada;
    string medidaArrastrada;

    int puntaje = 0;
    int rondaActual = 1;
    const int TOTAL_RONDAS = 5;

    IDispatcherTimer timer;
    int tiempoRestante;
    const int TIEMPO_POR_RONDA = 60;
    

    bool vozInicialDicha = false;



    List<List<(string Texto, string Medida)>> rondas;

    public juego3n2()
    {
        InitializeComponent();
        PrepararRondas();
        ConfigurarDrops();
        IniciarTimer();
        CargarRonda();
    }

    void PrepararRondas()
    {
        rondas = new()
        {
             // 🔹 RONDA 1 – NIVEL 2
        new()
        {
            ("Grosor de una moneda", "cm"),
            ("Diámetro de un botón", "cm"),
            ("Espesor de una tarjeta", "cm"),
            ("Altura de un vaso", "cm"),

            ("Ancho de una habitación", "m"),
            ("Largo de una escalera", "m"),

            ("Trayecto del metro", "km"),
            ("Viaje interprovincial", "km")
        },

        // 🔹 RONDA 2 – NIVEL 2
        new()
        {
            ("Ancho de una pulsera", "cm"),
            ("Espesor de una tapa", "cm"),
            ("Grosor de un cartón", "cm"),
            ("Diámetro de un frasco", "cm"),

            ("Longitud de un puente", "m"),
            ("Altura de un semáforo", "m"),

            ("Ruta de transporte escolar", "km"),
            ("Recorrido turístico", "km")
        },

        // 🔹 RONDA 3 – NIVEL 2
        new()
        {
            ("Grosor de una cinta", "cm"),
            ("Espesor de un boleto", "cm"),
            ("Ancho de una cuerda", "cm"),
            ("Diámetro de una tapa", "cm"),

            ("Largo de un corredor", "m"),
            ("Altura de una pared", "m"),

            ("Camino rural", "km"),
            ("Trayecto interurbano", "km")
        },

        // 🔹 RONDA 4 – NIVEL 2
        new()
        {
            ("Espesor de un cuaderno delgado", "cm"),
            ("Grosor de una hoja plástica", "cm"),
            ("Ancho de una carpeta", "cm"),
            ("Diámetro de un plato pequeño", "cm"),

            ("Longitud de una rampa", "m"),
            ("Altura de una torre baja", "m"),

            ("Recorrido fluvial", "km"),
            ("Ruta comercial", "km")
        },

        // 🔹 RONDA 5 – NIVEL 2
        new()
        {
            ("Espesor de una caja", "cm"),
            ("Grosor de una libreta", "cm"),
            ("Diámetro de una botella", "cm"),
            ("Ancho de un libro cerrado", "cm"),

            ("Altura de una reja", "m"),
            ("Longitud de un pasillo largo", "m"),

            ("Tramo de autopista", "km"),
            ("Ruta nacional", "km")
        }
    };
    }

    void IniciarTimer()
    {
        timer?.Stop();

        tiempoRestante = TIEMPO_POR_RONDA;
        TimerLabel.Text = $"Tiempo: {tiempoRestante} s";

        timer = Dispatcher.CreateTimer();
        timer.Interval = TimeSpan.FromSeconds(1);

        timer.Tick += (s, e) =>
        {
            tiempoRestante--;
            TimerLabel.Text = $"Tiempo: {tiempoRestante} s";

            if (tiempoRestante <= 0)
            {
                timer.Stop();
                _ = Hablar("Tiempo terminado");
                AvanzarRonda();
            }
        };

        timer.Start();
    }

    void CargarRonda()
    {
        ObjetosPanel.Children.Clear();
        LimpiarStacks();

        RondaLabel.Text = $"Ronda {rondaActual} / {TOTAL_RONDAS}";
        ScoreLabel.Text = $"Puntaje: {puntaje}";

        var ronda = rondas[rondaActual - 1]
            .OrderBy(x => Guid.NewGuid());

        foreach (var item in ronda)
            ObjetosPanel.Children.Add(CrearTarjeta(item.Texto, item.Medida));

        // ✅ AQUÍ se inicia el timer correctamente
        IniciarTimer();
    }

    void LimpiarStacks()
    {
        while (MetroStack.Children.Count > 1)
            MetroStack.Children.RemoveAt(1);
        while (CentimetroStack.Children.Count > 1)
            CentimetroStack.Children.RemoveAt(1);
        while (KilometroStack.Children.Count > 1)
            KilometroStack.Children.RemoveAt(1);
    }

    Frame CrearTarjeta(string texto, string medida)
    {
        var frame = new Frame
        {
            BackgroundColor = Color.FromArgb("#F1F5FF"),
            CornerRadius = 14,
            Padding = 12,
            HasShadow = true
        };

        frame.Content = new Label
        {
            Text = texto,
            FontSize = 16,
            TextColor = Colors.Black
        };

        var drag = new DragGestureRecognizer();
        drag.DragStarting += (s, e) =>
        {
            tarjetaArrastrada = frame;
            medidaArrastrada = medida;
            _ = Hablar(texto);
        };

        frame.GestureRecognizers.Add(drag);
        return frame;
    }

    void ConfigurarDrops()
    {
        AgregarDrop(MetroFrame, "m");
        AgregarDrop(CentimetroFrame, "cm");
        AgregarDrop(KilometroFrame, "km");
    }

    void AgregarDrop(Frame destino, string correcta)
    {
        var drop = new DropGestureRecognizer();

        drop.Drop += async (s, e) =>
        {
            if (tarjetaArrastrada == null)
                return;

            if (tarjetaArrastrada.Content is not Label lbl)
                return;

            var texto = lbl.Text;

            if (medidaArrastrada == correcta)
            {
                ObjetosPanel.Children.Remove(tarjetaArrastrada);

                var nuevoLabel = new Label
                {
                    Text = "• " + texto,
                    FontSize = 14,
                    TextColor = Colors.Black
                };

                if (correcta == "m")
                    MetroStack.Children.Add(nuevoLabel);
                else if (correcta == "cm")
                    CentimetroStack.Children.Add(nuevoLabel);
                else
                    KilometroStack.Children.Add(nuevoLabel);

                puntaje++;
                ScoreLabel.Text = $"Puntaje: {puntaje}";
                await Hablar("Correcto");
            }
            else
            {
                await Hablar("Intenta de nuevo");
            }

            tarjetaArrastrada = null;
            medidaArrastrada = null;

            if (ObjetosPanel.Children.Count == 0)
                AvanzarRonda();
        };

        destino.GestureRecognizers.Add(drop);
    }

    async void AvanzarRonda()
    {
        timer.Stop();
        rondaActual++;

        if (rondaActual <= TOTAL_RONDAS)
        {
            await Hablar($"Nueva ronda");
            CargarRonda();
        }
        else
        {
            await Hablar($"Juego terminado. Puntaje {puntaje}");
            ReiniciarBtn.IsVisible = true;
        }
    }

   
       private async Task Hablar(string mensaje)
    {
        await voiceLock.WaitAsync();

        try
        {
            ttsCts?.Cancel();
            ttsCts = new CancellationTokenSource();

            await TextToSpeech.Default.SpeakAsync(mensaje, cancelToken: ttsCts.Token);
        }
        catch (OperationCanceledException)
        {
            // Ignorado al cancelar la voz
        }
        finally
        {
            voiceLock.Release();
        }
    }

    protected override void OnNavigatedFrom(NavigatedFromEventArgs args)
    {
        base.OnNavigatedFrom(args);

        // 🔹 Cancela la voz si el usuario presiona la flecha del Shell
        ttsCts?.Cancel();

        // 🔹 Detiene el timer también
        timer?.Stop();
    }
    protected override void OnAppearing()
    {
        base.OnAppearing();

        if (!vozInicialDicha)
        {
            vozInicialDicha = true;

            _ = Hablar(
                "Nivel dos. " +
                "Arrastra cada objeto a la medida correcta. " +
                "Concéntrate y diviértete. " +
                "¡Tú puedes!"
            );
        }
    }
    void OnRestart(object sender, EventArgs e)
    {
        puntaje = 0;
        rondaActual = 1;
        ReiniciarBtn.IsVisible = false;
        CargarRonda();
    }
}
