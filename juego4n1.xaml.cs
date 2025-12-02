using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Devices;
using Microsoft.Maui.Dispatching;
using Microsoft.Maui.Graphics;
using Microsoft.Maui.Layouts;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace JUEGO1P;

public partial class juego4n1 : ContentPage
{
    // -----------------------
    // Configurables
    // -----------------------
    const int MAX_RONDAS = 6;
    const int ROUND_SECONDS = 25;          // segundos por ronda
    const int BASE_ORB_FALL_MS = 3000;     // tiempo base de caída (ms)
    const int BASE_SPAWN_MS = 900;         // intervalo spawn base

    // -----------------------
    // Estado del juego
    // -----------------------
    int puntaje = 0;
    int vidas = 3;
    int ronda = 1;
    bool juegoEnCurso = false;

    // Target actual (intervalo)
    int targetStart = 0;
    int targetLength = 0;
    string targetDesc = "";

    // Combo / multiplicador
    int combo = 0;
    DateTime? comboExpiresAt = null;

    // Orb management
    readonly Random rnd = new();
    List<Frame> activeOrbs = new();

    // Timers
    IDispatcherTimer? spawnTimer;
    IDispatcherTimer? gameTimer;
    IDispatcherTimer? roundTimer;

    // fall speed adjustable
    int orbFallSpeed = BASE_ORB_FALL_MS;
    bool slowActive = false;

    // power-ups cooldown state
    bool slowOnCooldown = false;
    bool clearOnCooldown = false;
    bool x2OnCooldown = false;
    DateTime? doubleTickMultiplierEnd = null;

    // TTS & voice lock
    readonly SemaphoreSlim voiceLock = new(1, 1);
    CancellationTokenSource? ttsCts = null;
    bool hablando => ttsCts != null;

    public juego4n1()
    {
        InitializeComponent();

        // Wire events
        StartBtn.Clicked += StartBtn_Clicked;
        ReiniciarBtn.Clicked += ReiniciarBtn_Clicked;

        PowerSlowBtn.Clicked += PowerSlowBtn_Clicked;
        PowerClearBtn.Clicked += PowerClearBtn_Clicked;
        PowerX2Btn.Clicked += PowerX2Btn_Clicked;

        // Timers
        spawnTimer = Dispatcher.CreateTimer();
        spawnTimer.Interval = TimeSpan.FromMilliseconds(BASE_SPAWN_MS);
        spawnTimer.Tick += SpawnTimer_Tick;

        gameTimer = Dispatcher.CreateTimer();
        gameTimer.Interval = TimeSpan.FromMilliseconds(200);
        gameTimer.Tick += GameTimer_Tick;

        roundTimer = Dispatcher.CreateTimer();
        roundTimer.Interval = TimeSpan.FromSeconds(1);
        roundTimer.Tick += RoundTimer_Tick;

        UpdateUi();
    }

    void UpdateUi()
    {
        ScoreLabel.Text = $"Puntaje: {puntaje}";
        LivesLabel.Text = $"Vidas: {vidas}";
        RoundLabel.Text = $"Ronda: {ronda} / {MAX_RONDAS}";
        ComboLabel.Text = $"Combo: x{Math.Max(1, 1 + combo / 3)}";
        TargetLabel.Text = $"Objetivo: {targetDesc}";
    }

    // --------------------------
    // Start / Round lifecycle
    // --------------------------
    async void StartBtn_Clicked(object sender, EventArgs e)
    {
        if (juegoEnCurso) return;

        // preparar objetivo concreto por ronda
        PickTargetForRound();

        // mensaje e instrucción
        SetInteractivo(false);
        await SpeakAsync($"Ronda {ronda}. {InstructionLabel.Text} {TargetLabel.Text}");
        SetInteractivo(true);

        StartRound();
    }

    void StartRound()
    {
        juegoEnCurso = true;
        StartBtn.IsEnabled = false;
        ReiniciarBtn.IsVisible = false;

        // limpiar orbes previas
        foreach (var o in activeOrbs.ToList()) RemoveOrb(o, false);
        activeOrbs.Clear();

        // ajustar spawn y velocidad según ronda
        spawnTimer!.Interval = TimeSpan.FromMilliseconds(Math.Max(300, BASE_SPAWN_MS - (ronda - 1) * 80));
        orbFallSpeed = Math.Max(1000, BASE_ORB_FALL_MS - (ronda - 1) * 250);

        spawnTimer.Start();
        gameTimer!.Start();

        // iniciar roundTimer
        roundProgress = 1.0;
        remainingSeconds = ROUND_SECONDS;
        RoundProgress.Progress = 1;
        TimerLabel.Text = FormatSeconds(remainingSeconds);
        roundTimer.Start();
    }

    void EndRound()
    {
        spawnTimer?.Stop();
        gameTimer?.Stop();
        roundTimer?.Stop();

        juegoEnCurso = false;
        StartBtn.IsEnabled = true;
        ReiniciarBtn.IsVisible = true;

        if (vidas <= 0)
        {
            _ = SpeakAsync($"Has perdido todas las vidas. Puntaje final: {puntaje}.");
            ReiniciarBtn.Text = "Jugar otra vez";
        }
        else if (ronda >= MAX_RONDAS)
        {
            _ = SpeakAsync($"Juego terminado. Puntaje final: {puntaje}.");
            ReiniciarBtn.Text = "Jugar otra vez";
        }
        else
        {
            ronda++;
            RoundLabel.Text = $"Ronda: {Math.Min(ronda, MAX_RONDAS)} / {MAX_RONDAS}";
            _ = SpeakAsync($"Ronda finalizada. Puntaje actual {puntaje}.");
        }

        UpdateUi();
    }

    void ReiniciarBtn_Clicked(object sender, EventArgs e)
    {
        CancelarVoz();
        ResetGame();
    }

    void ResetGame()
    {
        puntaje = 0;
        vidas = 3;
        ronda = 1;
        combo = 0;
        doubleTickMultiplierEnd = null;
        slowActive = false;
        slowOnCooldown = clearOnCooldown = x2OnCooldown = false;
        PowerSlowCd.Text = PowerClearCd.Text = PowerX2Cd.Text = "";

        foreach (var o in activeOrbs.ToList()) RemoveOrb(o, false);
        activeOrbs.Clear();

        ReiniciarBtn.IsVisible = false;
        StartBtn.IsEnabled = true;
        UpdateUi();
    }

    // --------------------------
    // Target / reglas
    // --------------------------
    void PickTargetForRound()
    {
        // elegimos Siglo / Década / Lustro y un intervalo concreto
        var tipo = rnd.Next(0, 3); // 0 Siglo, 1 Década, 2 Lustro
        if (tipo == 0)
        {
            // siglos entre 1500 y 2000 (ej 1500..1599, 1600..1699 ... 2000..2099)
            int centuryStart = rnd.Next(15, 21) * 100;
            targetStart = centuryStart;
            targetLength = 100;
            targetDesc = $"Siglo {centuryStart} - {centuryStart + 99}";
            InstructionLabel.Text = "Atrapa solo las orbes cuya fecha pertenezca a este siglo.";
        }
        else if (tipo == 1)
        {
            // décadas entre 1500 y 2090 (ej 1990..1999)
            int decStart = rnd.Next(150, 210) * 10;
            targetStart = decStart;
            targetLength = 10;
            targetDesc = $"Década {decStart} - {decStart + 9}";
            InstructionLabel.Text = "Atrapa solo las orbes de esta década.";
        }
        else
        {
            // lustros: 5 años
            int lustroBase = rnd.Next(1500, 2096);
            lustroBase = (lustroBase / 5) * 5;
            targetStart = lustroBase;
            targetLength = 5;
            targetDesc = $"Lustro {lustroBase} - {lustroBase + 4}";
            InstructionLabel.Text = "Atrapa solo las orbes del lustro indicado (grupo de 5 años).";
        }

        UpdateUi();
    }

    bool IsOrbCorrect(Frame orb)
    {
        if (orb.BindingContext is not OrbMetadata m) return false;
        int y = m.Year;
        return y >= targetStart && y < (targetStart + targetLength);
    }

    // --------------------------
    // Spawn / animaciones
    // --------------------------
    class OrbMetadata { public int Year; public bool Fell = false; }

    void SpawnTimer_Tick(object? s, EventArgs e)
    {
        if (!juegoEnCurso) return;
        CreateOrb();
    }

    void GameTimer_Tick(object? s, EventArgs e)
    {
        // limpiar orbes que hayan marcado Fell = true
        var toRemove = activeOrbs.Where(o => o.BindingContext is OrbMetadata m && m.Fell).ToList();
        foreach (var r in toRemove) RemoveOrb(r, true);

        // combo expire check
        if (comboExpiresAt != null && DateTime.UtcNow > comboExpiresAt)
        {
            combo = 0;
            comboExpiresAt = null;
            MainThread.BeginInvokeOnMainThread(() => ComboLabel.Text = $"Combo: x1");
        }

        // power-up cooldown labels (simple)
        UpdateCooldownLabels();
    }

    void CreateOrb()
    {
        int year = rnd.Next(1500, 2100);

        var lbl = new Label
        {
            Text = year.ToString(),
            FontSize = 16,
            TextColor = Colors.White,
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center,
            HorizontalTextAlignment = TextAlignment.Center,
            VerticalTextAlignment = TextAlignment.Center
        };

        var frame = new Frame
        {
            Content = lbl,
            WidthRequest = 78,
            HeightRequest = 78,
            CornerRadius = 39,
            BackgroundColor = GetRandomOrbColor(),
            HasShadow = true
        };

        frame.BindingContext = new OrbMetadata { Year = year };

        double containerWidth = Math.Max(OrbContainer.Width, 300);
        double x = rnd.Next(8, (int)Math.Max(8, containerWidth - 88));
        double startY = -80;
        AbsoluteLayout.SetLayoutBounds(frame, new Rect(x, startY, 78, 78));
        AbsoluteLayout.SetLayoutFlags(frame, AbsoluteLayoutFlags.None);

        MainThread.BeginInvokeOnMainThread(() =>
        {
            OrbContainer.Children.Add(frame);
            activeOrbs.Add(frame);
        });

        // tap
        var tap = new TapGestureRecognizer();
        tap.Tapped += async (s, e) =>
        {
            if (hablando || !juegoEnCurso) return;
            await HandleOrbTap(frame);
        };
        frame.GestureRecognizers.Add(tap);

        // animate falling on UI thread
        Task.Run(async () =>
        {
            // slight random delay to stagger orbs
            await Task.Delay(rnd.Next(10, 140));
            try
            {
                double targetY = (OrbContainer.Height > 0 ? OrbContainer.Height : 520) + 60;
                int duration = slowActive ? orbFallSpeed * 2 : orbFallSpeed;

                await Dispatcher.DispatchAsync(async () =>
                {
                    try
                    {
                        await frame.TranslateTo(0, targetY, (uint)duration, Easing.Linear);
                        if (frame.BindingContext is OrbMetadata m) m.Fell = true;
                    }
                    catch
                    {
                        if (frame.BindingContext is OrbMetadata m) m.Fell = true;
                    }
                });
            }
            catch { }
        });
    }

    Color GetRandomOrbColor()
    {
        var palette = new[] { "#5AB3FF", "#FFB86B", "#9BE56A", "#C88CFF", "#FF7BAA" };
        return Color.Parse(palette[rnd.Next(palette.Length)]);
    }

    // --------------------------
    // Tapping / evaluación
    // --------------------------
    async Task HandleOrbTap(Frame orb)
    {
        if (orb.BindingContext is not OrbMetadata meta) return;

        bool correct = IsOrbCorrect(orb);

        if (correct)
        {
            // aumentar combo / multiplicador
            combo++;
            comboExpiresAt = DateTime.UtcNow.AddSeconds(4); // si no aciertas en 4s combo se resetea
            int mult = GetTapMultiplier();
            int gained = 10 * mult;
            puntaje += gained;

            // visual feedback
            MainThread.BeginInvokeOnMainThread(() =>
            {
                orb.BackgroundColor = Colors.Green;
                ComboLabel.Text = $"Combo: x{Math.Max(1, 1 + combo / 3)}";
                ScoreLabel.Text = $"Puntaje: {puntaje}";
            });

            // haptic
            try { Vibration.Default.Vibrate(50); } catch { }

            await Task.Delay(160);
            RemoveOrb(orb, false);

            await SpeakAsync($"¡Correcto! {meta.Year}.");
        }
        else
        {
            vidas--;
            MainThread.BeginInvokeOnMainThread(() =>
            {
                orb.BackgroundColor = Colors.Red;
                LivesLabel.Text = $"Vidas: {vidas}";
            });

            try { Vibration.Default.Vibrate(200); } catch { }

            await Task.Delay(260);
            RemoveOrb(orb, false);

            await SpeakAsync($"Incorrecto. {meta.Year} no corresponde.");

            // reset combo on mistake
            combo = 0;
            comboExpiresAt = null;
            MainThread.BeginInvokeOnMainThread(() => ComboLabel.Text = $"Combo: x1");

            if (vidas <= 0)
            {
                await SpeakAsync($"Has perdido todas las vidas. Puntaje final {puntaje}.");
                EndRound();
            }
        }
    }

    int GetTapMultiplier()
    {
        int baseMult = 1 + (combo / 3); // cada 3 aciertos aumenta mult
        if (doubleTickMultiplierEnd != null && DateTime.UtcNow < doubleTickMultiplierEnd) baseMult *= 2;
        return baseMult;
    }

    // --------------------------
    // Remove orb / caída penalización
    // --------------------------
    void RemoveOrb(Frame orb, bool fromFall)
    {
        try
        {
            if (orb == null) return;
            bool wasMeta = orbBindingContextIsMeta(orb);

            if (wasMeta && fromFall && IsOrbCorrect(orb))
            {
                // penalización: orbe correcta cayó
                puntaje = Math.Max(0, puntaje - 5);
                MainThread.BeginInvokeOnMainThread(() => ScoreLabel.Text = $"Puntaje: {puntaje}");
                _ = SpeakAsync("Perdiste puntos, se cayó una orbe correcta.");
            }

            MainThread.BeginInvokeOnMainThread(() =>
            {
                if (OrbContainer.Children.Contains(orb))
                    OrbContainer.Children.Remove(orb);
                activeOrbs.Remove(orb);
            });
        }
        catch { }
    }

    static bool orbBindingContextIsMeta(Frame orb) => orb?.BindingContext is OrbMetadata;

    // --------------------------
    // Round timer UI
    // --------------------------
    int remainingSeconds = 0;
    double roundProgress = 1.0;

    void RoundTimer_Tick(object? s, EventArgs e)
    {
        if (!juegoEnCurso) return;
        remainingSeconds--;
        roundProgress = Math.Max(0, (double)remainingSeconds / ROUND_SECONDS);
        RoundProgress.Progress = roundProgress;
        TimerLabel.Text = FormatSeconds(remainingSeconds);

        if (remainingSeconds <= 0)
        {
            roundTimer?.Stop();
            EndRound();
        }
    }

    string FormatSeconds(int secs)
    {
        if (secs < 0) secs = 0;
        int m = secs / 60;
        int s = secs % 60;
        return $"{m:00}:{s:00}";
    }

    // --------------------------
    // Power-ups
    // --------------------------
    async void PowerSlowBtn_Clicked(object sender, EventArgs e)
    {
        if (hablando || !juegoEnCurso || slowOnCooldown) return;
        slowOnCooldown = true;
        PowerSlowBtn.IsEnabled = false;
        PowerSlowCd.Text = "Cooldown 10s";
        slowActive = true;
        int prev = orbFallSpeed;
        orbFallSpeed = Math.Min(orbFallSpeed * 2, 12000);

        await SpeakAsync("Ralentizando orbes por 6 segundos");
        await Task.Delay(6000);

        orbFallSpeed = prev;
        slowActive = false;
        PowerSlowCd.Text = "En enfriamiento...";

        // cooldown 10s
        _ = Task.Run(async () =>
        {
            await Task.Delay(10000);
            slowOnCooldown = false;
            MainThread.BeginInvokeOnMainThread(() =>
            {
                PowerSlowBtn.IsEnabled = true;
                PowerSlowCd.Text = "";
            });
        });
    }

    async void PowerClearBtn_Clicked(object sender, EventArgs e)
    {
        if (hablando || !juegoEnCurso || clearOnCooldown) return;
        clearOnCooldown = true;
        PowerClearBtn.IsEnabled = false;
        PowerClearCd.Text = "Cooldown 8s";

        await SpeakAsync("Eliminando orbes incorrectas");
        var toRemove = activeOrbs.Where(f => !IsOrbCorrect(f)).ToList();
        foreach (var f in toRemove) RemoveOrb(f, false);

        await Task.Delay(150);

        // cooldown
        _ = Task.Run(async () =>
        {
            await Task.Delay(8000);
            clearOnCooldown = false;
            MainThread.BeginInvokeOnMainThread(() =>
            {
                PowerClearBtn.IsEnabled = true;
                PowerClearCd.Text = "";
            });
        });
    }

    async void PowerX2Btn_Clicked(object sender, EventArgs e)
    {
        if (hablando || !juegoEnCurso || x2OnCooldown) return;
        x2OnCooldown = true;
        PowerX2Btn.IsEnabled = false;
        PowerX2Cd.Text = "Cooldown 12s";

        await SpeakAsync("Puntos dobles por 8 segundos");
        doubleTickMultiplierEnd = DateTime.UtcNow.AddSeconds(8);

        // cooldown
        _ = Task.Run(async () =>
        {
            await Task.Delay(12000);
            x2OnCooldown = false;
            MainThread.BeginInvokeOnMainThread(() =>
            {
                PowerX2Btn.IsEnabled = true;
                PowerX2Cd.Text = "";
            });
        });
    }

    void UpdateCooldownLabels()
    {
        // this method runs on gameTimer tick, called frequently - but we keep labels updated simply in power-up code.
        // you can extend to show remaining cooldown seconds if desired.
    }

    // --------------------------
    // TTS helpers
    // --------------------------
    async Task SpeakAsync(string text)
    {
        await voiceLock.WaitAsync();
        try
        {
            try { ttsCts?.Cancel(); ttsCts?.Dispose(); } catch { }
            ttsCts = new CancellationTokenSource();

            SetInteractivo(false);
            await TextToSpeech.Default.SpeakAsync(text, cancelToken: ttsCts.Token);
        }
        catch (OperationCanceledException) { }
        catch { }
        finally
        {
            try { voiceLock.Release(); } catch { }
            SetInteractivo(true);
            try { ttsCts?.Dispose(); ttsCts = null; } catch { }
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

    void SetInteractivo(bool enabled)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            PowerSlowBtn.IsEnabled = enabled && juegoEnCurso && !slowOnCooldown;
            PowerClearBtn.IsEnabled = enabled && juegoEnCurso && !clearOnCooldown;
            PowerX2Btn.IsEnabled = enabled && juegoEnCurso && !x2OnCooldown;
            StartBtn.IsEnabled = enabled && !juegoEnCurso;
            ReiniciarBtn.IsEnabled = enabled;
            OrbContainer.InputTransparent = !enabled;
        });
    }

    // --------------------------
    // Navigation / lifecycle cleanup
    // --------------------------
    protected override void OnNavigatedFrom(Microsoft.Maui.Controls.NavigatedFromEventArgs args)
    {
        base.OnNavigatedFrom(args);
        CancelarVoz();
        spawnTimer?.Stop();
        gameTimer?.Stop();
        roundTimer?.Stop();
    }

    protected override bool OnBackButtonPressed()
    {
        CancelarVoz();
        spawnTimer?.Stop();
        gameTimer?.Stop();
        roundTimer?.Stop();
        return base.OnBackButtonPressed();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        CancelarVoz();
        spawnTimer?.Stop();
        gameTimer?.Stop();
        roundTimer?.Stop();
    }
}