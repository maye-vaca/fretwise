using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using GuitarCoach.Core;
using GuitarCoach.Services;
using GuitarCoach.Controls;
using Windows.UI.Core;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Automation;
using Windows.UI.Xaml.Automation.Peers;
using Windows.UI.Xaml.Data;
using Windows.UI.Xaml.Media;
using Windows.UI.Xaml.Shapes;

namespace GuitarCoach
{
    public sealed partial class MainPage
    {
        private Microphone microphone;
        private bool startingMicrophone;
        private Button microphoneButton;
        private TextBlock detectedNote, tuningFeedback, streamFeedback, tunerState;
        private ProgressBar inputLevel;
        private Slider centsNeedle;
        private int tunerTarget = -1, stableTunerMidi = -1, tunerFrames;
        private readonly Stopwatch audioClock = Stopwatch.StartNew();
        private readonly AnnouncementGate tunerAnnouncements = new AnnouncementGate();
        private const string LiveMicrophoneStatus = "Microphone live. Local single-note analysis only; no recording or upload.";
        public void StopMicrophone()
        {
            var old = microphone; microphone = null;
            if (old != null) old.Dispose();
            UpdateMicrophoneButton();
            if (inputLevel != null) inputLevel.Value = 0;
            if (MicStatus != null && !MicStatus.Text.StartsWith("Progress"))
                SetStatus(MicStatus, "Microphone off. Audio is never recorded, stored or uploaded.");
            if (streamFeedback != null) SetStatus(streamFeedback, "Microphone stopped. Press Start microphone to listen again.");
            if (old != null && currentPage == "Tuner" && tunerState != null)
            {
                detectedNote.Text = "--"; tuningFeedback.Text = "No live reading."; centsNeedle.Value = 0;
                SetStatus(tunerState, "Microphone stopped. Start microphone to tune.");
            }
        }
        private async Task StartMicrophone()
        {
            if (microphone != null || startingMicrophone) return;
            if (metronomeState.MicrophoneStarting())
                StopMetronome("Click stopped before microphone access. Select Visual only for silent beat guidance while listening.");
            if (clickTailGuard.Armed) clickTailGuard.Arm();
            startingMicrophone = true;
            tunerAnnouncements.Reset(); playAnnouncements.Reset();
            var capture = new Microphone(); microphone = capture;
            UpdateMicrophoneButton();
            capture.Reading += reading =>
            {
                var ignored = Dispatcher.RunAsync(CoreDispatcherPriority.Normal, async () =>
                {
                    if (microphone != capture) return;
                    SetStatus(MicStatus, LiveMicrophoneStatus);
                    if (inputLevel != null) inputLevel.Value = Math.Min(1, reading.Level * 8);
                    bool waitingForQuiet = clickTailGuard.Armed;
                    if (!clickTailGuard.Observe(reading, audioClock.Elapsed.TotalMilliseconds))
                    {
                        const string quiet = "Click is off. Mute your strings briefly: waiting for quiet before pitch checking.";
                        if (streamFeedback != null) SetStatus(streamFeedback, quiet);
                        return;
                    }
                    if (waitingForQuiet && streamFeedback != null) SetStatus(streamFeedback, "Quiet detected. Listening locally; play the first note.");
                    if (currentPage == "Tuner") UpdateTuner(reading);
                    if (currentPage == "Quiz me" && playGrader != null) await UpdatePlay(reading);
                });
            };
            capture.Failed += message =>
            {
                var ignored = Dispatcher.RunAsync(CoreDispatcherPriority.Normal, () =>
                {
                    if (microphone != capture) return;
                    StopMicrophone(); SetStatus(MicStatus, message);
                    if (streamFeedback != null) SetStatus(streamFeedback, message);
                });
            };
            try
            {
                SetStatus(MicStatus, "Requesting microphone access...");
                await capture.StartAsync();
                if (microphone == capture)
                {
                    SetStatus(MicStatus, LiveMicrophoneStatus);
                    if (streamFeedback != null) SetStatus(streamFeedback, "Listening locally. Play one clean note.");
                }
            }
            catch (Exception ex) when (ex is UnauthorizedAccessException || ex is InvalidOperationException || ex is COMException || ex is ObjectDisposedException)
            {
                if (microphone == capture)
                {
                    StopMicrophone();
                    string message = ex is UnauthorizedAccessException || ex.HResult == unchecked((int)0x80070005) ?
                        "Microphone permission denied. Windows Settings > Privacy & security > Microphone: allow Fretwise. Theory practice still works." :
                        "Microphone error: " + ex.Message;
                    SetStatus(MicStatus, message);
                    if (streamFeedback != null) SetStatus(streamFeedback, message);
                }
            }
            finally { startingMicrophone = false; UpdateMicrophoneButton(); }
        }
        private void UpdateMicrophoneButton()
        {
            if (microphoneButton == null) return;
            bool active = microphone != null;
            string label = active ? startingMicrophone ? "Cancel microphone" : "Stop microphone" :
                startingMicrophone ? "Finishing request..." : "Start microphone";
            microphoneButton.IsEnabled = active || !startingMicrophone;
            AutomationProperties.SetName(microphoneButton, label);
            AutomationProperties.SetItemStatus(microphoneButton, active ?
                startingMicrophone ? "Requesting microphone access" : "Microphone on" : "Microphone off");
            var content = new Grid();
            content.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            content.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            var icon = new Grid { Width = 22, Height = 22, VerticalAlignment = VerticalAlignment.Center };
            AutomationProperties.SetAccessibilityView(icon, AccessibilityView.Raw);
            var mic = new SymbolIcon(Symbol.Microphone);
            AutomationProperties.SetAccessibilityView(mic, AccessibilityView.Raw);
            mic.SetBinding(SymbolIcon.ForegroundProperty, new Binding { Source = microphoneButton, Path = new PropertyPath("Foreground") });
            icon.Children.Add(mic);
            if (active)
            {
                var slash = new Line { X1 = 2, Y1 = 21, X2 = 21, Y2 = 2, StrokeThickness = 2 };
                AutomationProperties.SetAccessibilityView(slash, AccessibilityView.Raw);
                slash.SetBinding(Shape.StrokeProperty, new Binding { Source = microphoneButton, Path = new PropertyPath("Foreground") });
                icon.Children.Add(slash);
            }
            content.Children.Add(icon);
            var text = new TextBlock { Text = label, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(10, 0, 0, 0) };
            Grid.SetColumn(text, 1); content.Children.Add(text);
            microphoneButton.Content = content;
        }
        private void AudioControls(StackPanel panel)
        {
            var controls = Row();
            microphoneButton = PrimaryButton("Start microphone", async () =>
            {
                if (microphone != null) StopMicrophone();
                else await StartMicrophone();
            });
            UpdateMicrophoneButton();
            controls.Children.Add(microphoneButton);
            panel.Children.Add(controls);
            panel.Children.Add(Label("INPUT LEVEL", 11));
            inputLevel = new ProgressBar { Minimum = 0, Maximum = 1, Height = 8, Margin = new Thickness(0, 0, 0, 15) };
            panel.Children.Add(inputLevel);
            streamFeedback = StatusLabel("Microphone off. Start only when you want to listen.", 13); panel.Children.Add(streamFeedback);
            panel.Children.Add(Label("One note at a time. No audio is saved or uploaded. Strummed chords and fingering are not recognized.", 12));
        }
        private void ShowTuner()
        {
            var card = Card("Pluck a string and let it ring.", "Standard tuning: E2 A2 D3 G3 B3 E4 / A4 = 440 Hz");
            var row = Row();
            row.Children.Add(Choice("String target", new[] { "Auto / nearest guitar string", "6 / E2", "5 / A2", "4 / D3", "3 / G3", "2 / B3", "1 / E4" },
                tunerTarget < 0 ? "Auto / nearest guitar string" : new[] { "6 / E2", "5 / A2", "4 / D3", "3 / G3", "2 / B3", "1 / E4" }[tunerTarget],
                v => { tunerTarget = v.StartsWith("Auto") ? -1 : 6 - int.Parse(v.Substring(0, 1)); stableTunerMidi = -1; tunerFrames = 0; },
                "Auto chooses the nearest standard string by frequency. Choose a fixed target for a badly detuned string."));
            card.Children.Add(row);
            detectedNote = Label("--", 64); detectedNote.HorizontalAlignment = HorizontalAlignment.Center; card.Children.Add(detectedNote);
            tuningFeedback = Label("E2  A2  D3  G3  B3  E4", 20); tuningFeedback.TextAlignment = TextAlignment.Center; card.Children.Add(tuningFeedback);
            tunerState = StatusLabel("Start microphone to tune.", 20); tunerState.TextAlignment = TextAlignment.Center; card.Children.Add(tunerState);
            centsNeedle = new Slider { Minimum = -50, Maximum = 50, Value = 0, IsEnabled = false, Margin = new Thickness(0, 12, 0, 12) };
            card.Children.Add(centsNeedle);
            card.Children.Add(Label("FLAT  <                     0 cents / in tune +/- 5                     >  SHARP", 12));
            AudioControls(card);
            card.Children.Add(new Disclosure("tuning tips", Label("Auto chooses the nearest standard string by frequency, not just its note name. Choose a fixed string target when a string is badly detuned. Mute other strings and keep away from speakers. The meter clamps at +/-50 cents; the number shows the full deviation. In tune means within 5 cents."), "Guitar tuner"));
        }
        private void UpdateTuner(PitchReading reading)
        {
            if (!reading.Reliable)
            {
                tunerFrames = 0; stableTunerMidi = -1; detectedNote.Text = "--";
                tuningFeedback.Text = reading.Level < .006 ? "Waiting for a note / silence" : "Uncertain pitch / mute other strings and retry";
                TunerStatus(reading.Level < .006 ? "Waiting for a note." : "Uncertain pitch. Mute other strings and retry.");
                return;
            }
            int midi = reading.Midi;
            if (midi == stableTunerMidi) tunerFrames++; else { stableTunerMidi = midi; tunerFrames = 1; }
            if (tunerFrames < 3) { tuningFeedback.Text = "Stabilizing..."; TunerStatus("Waiting for a stable note."); return; }
            int target = tunerTarget >= 0 ? Music.OpenMidi[tunerTarget] : ClosestString(reading.Frequency);
            double cents = Music.Cents(reading.Frequency, target);
            detectedNote.Text = Music.MidiName(midi);
            detectedNote.Foreground = Math.Abs(cents) <= 5 ? Brush(101, 224, 193) : Brush(255, 207, 135);
            centsNeedle.Value = Math.Max(-50, Math.Min(50, cents));
            tuningFeedback.Text = reading.Frequency.ToString("F1") + " Hz / target " + Music.MidiName(target) + " / " +
                (cents >= 0 ? "+" : "") + cents.ToString("F1") + " cents / " + (Math.Abs(cents) <= 5 ? "IN TUNE" : cents < 0 ? "FLAT - raise pitch" : "SHARP - lower pitch");
            TunerStatus(Music.MidiName(target) + ": " + (Math.Abs(cents) <= 5 ? "In tune." : cents < 0 ? "Flat. Raise pitch." : "Sharp. Lower pitch."));
        }
        private void TunerStatus(string text)
        {
            SetStatus(tunerState, text, false);
            if (tunerAnnouncements.ShouldAnnounce(text, audioClock.Elapsed.TotalMilliseconds, 2000)) Announce(tunerState);
        }
        private static int ClosestString(double frequency)
        {
            int target = Music.OpenMidi[0];
            foreach (int candidate in Music.OpenMidi)
                if (Math.Abs(Music.Cents(frequency, candidate)) < Math.Abs(Music.Cents(frequency, target))) target = candidate;
            return target;
        }
    }
}
