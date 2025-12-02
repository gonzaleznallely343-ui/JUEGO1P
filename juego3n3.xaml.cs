using Microsoft.Maui.Controls;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Graphics;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Timers;
using Microsoft.Maui.Dispatching;
using Microsoft.Maui.Devices;



namespace JUEGO1P;

public partial class juego3n3 : ContentPage
{
    Frame tarjetaArrastrada;
    string medidaArrastrada;

    int puntaje = 0;
    int rondaActual = 1;
    const int TOTAL_RONDAS = 5;

    IDispatcherTimer timer;
    int tiempoRestante;
    const int TIEMPO_POR_RONDA = 40;


    bool vozInicialDicha = false;

    int erroresSeguidos = 0;
    bool bloqueado = false;

    CancellationTokenSource? ttsCts = null;
    SemaphoreSlim voiceLock = new(1, 1);



    List<List<(string Texto, string Medida)>> rondas;

    public juego3n3()
    {
        InitializeComponent();
        PrepararRondas();
        ConfigurarDrops();
        CargarRonda();


    }

    protected override void OnNavigatedFrom(NavigatedFromEventArgs args)
    {
        base.OnNavigatedFrom(args);

        ttsCts?.Cancel();    // ❌ DETIENE LA VOZ
        timer?.Stop();       // ❌ DETIENE EL TIMER
    }


    // -----------------------
    //     HABLAR CON CANCELACIÓN
    // -----------------------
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
            // Ignorar
        }
        finally
        {
            voiceLock.Release();
        }
    }




    void PrepararRondas()
    {
        rondas = new()
        {
               // 🔹 RONDA 1 – NIVEL 3
        new()
        {
            // cm
            ("Espesor de un paquete de hojas", "cm"),
            ("Diámetro de una taza grande", "cm"),
            ("Grosor de un cuaderno grueso", "cm"),
            ("Altura de un frasco mediano", "cm"),

            // m
            ("Largo de una sala de clases", "m"),
            ("Altura de un árbol pequeño", "m"),
            ("Ancho de una cochera", "m"),

            // km
            ("Distancia entre barrios cercanos", "km"),
            ("Recorrido diario del bus urbano", "km"),
            ("Trayecto corto intermunicipal", "km")
        },

        // 🔹 RONDA 2 – NIVEL 3
        new()
        {
            // cm
            ("Espesor de una caja reforzada", "cm"),
            ("Diámetro de una bandeja redonda", "cm"),
            ("Grosor de una agenda escolar", "cm"),
            ("Altura de un envase plástico", "cm"),

            // m
            ("Largo de un pasillo escolar", "m"),
            ("Altura de una reja metálica", "m"),
            ("Ancho de una cancha pequeña", "m"),

            // km
            ("Ruta diaria de transporte escolar", "km"),
            ("Recorrido urbano completo", "km"),
            ("Trayecto entre parroquias vecinas", "km")
        },

        // 🔹 RONDA 3 – NIVEL 3
        new()
        {
            // cm
            ("Espesor de un paquete compacto", "cm"),
            ("Diámetro de una tapa grande", "cm"),
            ("Grosor de un estuche cargado", "cm"),
            ("Altura de una botella grande", "cm"),

            // m
            ("Largo de un salón comunal", "m"),
            ("Altura de una pared externa", "m"),
            ("Ancho de un corredor principal", "m"),

            // km
            ("Distancia entre pueblos vecinos", "km"),
            ("Ruta comercial corta", "km"),
            ("Recorrido turístico local", "km")
        },

        // 🔹 RONDA 4 – NIVEL 3
        new()
        {
            // cm
            ("Espesor de un libro encuadernado", "cm"),
            ("Diámetro de un reloj mural", "cm"),
            ("Grosor de una carpeta llena", "cm"),
            ("Altura de una caja apilable", "cm"),

            // m
            ("Largo de una bodega mediana", "m"),
            ("Altura de una torre baja", "m"),
            ("Ancho de un auditorio", "m"),

            // km
            ("Ruta interprovincial corta", "km"),
            ("Trayecto regular de carga", "km"),
            ("Distancia entre cantones", "km")
        },

        // 🔹 RONDA 5 – NIVEL 3
        new()
        {
            // cm
            ("Espesor de un paquete sellado", "cm"),
            ("Diámetro de una olla grande", "cm"),
            ("Grosor de una enciclopedia", "cm"),
            ("Altura de un balde doméstico", "cm"),

            // m
            ("Largo de un galpón", "m"),
            ("Altura de una torre de luz", "m"),
            ("Ancho de un estacionamiento", "m"),

            // km
            ("Ruta nacional principal", "km"),
            ("Trayecto logístico regional", "km"),
            ("Recorrido terrestre prolongado", "km")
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

        
        // ✅ VOZ MOTIVADORA NIVEL 3
        _ = Hablar($"Ronda {rondaActual}. Concéntrate y clasifica correctamente.");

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
            if (bloqueado)
            {
                await Hablar("Espera");
                return;
            }

            if (tarjetaArrastrada == null)
                return;

            if (tarjetaArrastrada.Content is not Label lbl)
                return;

            var texto = lbl.Text;

            if (medidaArrastrada == correcta)
            {
                SemanticScreenReader.Announce("Correcto");

                erroresSeguidos = 0;

                ObjetosPanel.Children.Remove(tarjetaArrastrada);

                var nuevoLabel = new Label
                {
                    Text = "• " + texto,
                    FontSize = 14,
                    TextColor = Colors.Black,
                    Margin = new Thickness(6, 0)

                };

                if (correcta == "m")
                    MetroStack.Children.Add(nuevoLabel);
                else if (correcta == "cm")
                    CentimetroStack.Children.Add(nuevoLabel);
                else
                    KilometroStack.Children.Add(nuevoLabel);

                puntaje++;
                ScoreLabel.Text = $"Puntaje: {puntaje}";
                await Hablar("Muy bien, sigue así");
            }
            else
            {
                SemanticScreenReader.Announce("Error");


                erroresSeguidos++;

                // 🔴 EFECTO VISUAL DE ERROR
                tarjetaArrastrada.BackgroundColor = Colors.IndianRed;
                await Task.Delay(250);
                tarjetaArrastrada.BackgroundColor = Color.FromArgb("#F1F5FF");

                // 📳 VIBRACIÓN
                try
                {
                    Vibration.Vibrate(TimeSpan.FromMilliseconds(300));
                }
                catch { }


                await Hablar("Cuidado, piensa bien la medida");

                if (puntaje > 0)
                    puntaje--;

                ScoreLabel.Text = $"Puntaje: {puntaje}";

                if (erroresSeguidos == 2)
                {
                    tiempoRestante -= 5;
                    TimerLabel.Text = $"Tiempo: {tiempoRestante} s";
                    await Hablar("Pierdes tiempo por errores");
                }

                if (erroresSeguidos >= 3 && !bloqueado)
                {

                    bloqueado = true;
                    await Hablar("Demasiados errores. Pausa obligatoria.");

                    // 🔒 Bloquea interacción

                    ObjetosPanel.InputTransparent = true;


                    await Task.Delay(3000);
                    // 🔓 Desbloquea interacción

                    ObjetosPanel.InputTransparent = false;

                    erroresSeguidos = 0;
                    bloqueado = false;
                }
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

   
    protected override void OnAppearing()
    {
        base.OnAppearing();

        if (!vozInicialDicha)
        {
            vozInicialDicha = true;

            _ = Hablar(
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
