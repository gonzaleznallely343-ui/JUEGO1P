using Microsoft.Maui.Controls;
using Microsoft.Maui.ApplicationModel;   // TextToSpeech
using Microsoft.Maui.Graphics;           // Colors
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace JUEGO1P;


public partial class juego3n1 : ContentPage
{
    Frame tarjetaArrastrada;
    string medidaArrastrada;

    int puntaje = 0;
    int rondaActual = 1;
    const int TOTAL_RONDAS = 5;

    List<List<(string Texto, string Medida)>> rondas;

    bool vozInicialDicha = false;

    CancellationTokenSource ttsCts = new();

    public juego3n1()
    {
        InitializeComponent();
        PrepararRondas();
        ConfigurarDrops();
        CargarRonda();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        if (!vozInicialDicha)
        {
            vozInicialDicha = true;

            _ = Hablar(
                "Nivel uno. " +
                "Arrastra cada objeto a la medida correcta. " +
                "Concéntrate y diviértete. " +
                "¡Tú puedes!"
            );
        }
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();

        try { ttsCts.Cancel(); } catch { }
    }

    async Task Hablar(string mensaje)
    {
        try
        {
            ttsCts?.Cancel();
            ttsCts = new CancellationTokenSource();

            await TextToSpeech.Default.SpeakAsync(mensaje,
                cancelToken: ttsCts.Token);
        }
        catch { }
    }

    void PrepararRondas()
    {
        rondas = new()
        {
            new()
            {
                ("Un lápiz", "cm"),
                ("Una hoja", "cm"),
                ("Una mesa", "m"),
                ("Un escritorio", "m"),
                ("Una cuadra", "km"),
                ("Distancia al parque", "km")
            },
            new()
            {
                ("Un cuaderno", "cm"),
                ("Una regla", "cm"),
                ("Una puerta", "m"),
                ("Un pizarrón", "m"),
                ("Una carretera", "km"),
                ("Viaje entre pueblos", "km")
            },
            new()
            {
                ("Grosor de papel", "cm"),
                ("Un borrador", "cm"),
                ("Una cancha", "m"),
                ("Un pasillo", "m"),
                ("Ruta larga", "km"),
                ("Recorrido escolar", "km")
            },
            new()
            {
                ("Un libro", "cm"),
                ("Un celular", "cm"),
                ("Altura de un árbol", "m"),
                ("Un edificio bajo", "m"),
                ("Viaje provincial", "km"),
                ("Camino urbano", "km")
            },
            new()
            {
                ("Una aguja", "cm"),
                ("Un clip", "cm"),
                ("Un aula", "m"),
                ("Una piscina", "m"),
                ("Distancia entre ciudades", "km"),
                ("Carretera nacional", "km")
            }
        };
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

        var label = new Label
        {
            Text = texto,
            FontSize = 16,
            TextColor = Colors.Black
        };

        frame.Content = label;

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

            var texto = ((Label)tarjetaArrastrada.Content).Text;

            if (medidaArrastrada == correcta)
            {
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
        rondaActual++;

        if (rondaActual <= TOTAL_RONDAS)
        {
            await Hablar($"Ronda {rondaActual}");
            CargarRonda();
        }
        else
        {
            await Hablar("Juego terminado");
            ReiniciarBtn.IsVisible = true;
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