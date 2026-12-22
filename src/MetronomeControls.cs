using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using GuitarCoach.Core;
using GuitarCoach.Services;
using Windows.UI.Core;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Automation;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Input;

namespace GuitarCoach
{
    public sealed partial class MainPage
    {
        private readonly MetronomeSession metronomeState = new MetronomeSession();
        private readonly MetronomeClock visualBeat = new MetronomeClock();
        private readonly MicrophoneQuietGate clickTailGuard = new MicrophoneQuietGate();
        private readonly Stopwatch beatClock = new Stopwatch();
        private readonly DispatcherTimer beatTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(33) };
        private Metronome metronome;
        private Button metronomeButton;
        private TextBlock metronomeStatus, beatText;
        private TextBox tempoInput;
        private bool beatTimerAttached;
        private long visualSamples, displayedBeat = -1;

        private void AddMetronome(StackPanel panel)
        {
            var group = new StackPanel { Margin = new Thickness(0, 8, 0, 16) };
            group.Children.Add(Label("Practice metronome", 18));
            var controls = Row();
            tempoInput = new TextBox
            {
                Header = "Tempo (BPM)", Text = metronomeState.Tempo.ToString(),
                MinWidth = 120, Width = 130, MaxLength = 6,
                InputScope = new InputScope { Names = { new InputScopeName { NameValue = InputScopeNameValue.Number } } }
            };
            AutomationProperties.SetName(tempoInput, "Metronome tempo in beats per minute, 30 to 240");
            tempoInput.TextChanged += (s, e) =>
            {
                if (!metronomeState.SetTempo(tempoInput.Text))
                {
                    StopMetronome(metronomeState.Error);
                    return;
                }
                if (metronome != null) metronome.SetTempo(metronomeState.Tempo);
                visualBeat.SetTempo(metronomeState.Tempo);
                SetMetronomeStatus(metronomeState.Running ? RunningMetronomeText() : "Metronome stopped. Press Start when ready.");
                UpdateMetronomeButton();
            };
            controls.Children.Add(tempoInput);
            controls.Children.Add(Choice("Beat guidance", new[] { "Audible click", "Visual only" },
                metronomeState.Audible ? "Audible click" : "Visual only", mode =>
                {
                    StopMetronome();
                    metronomeState.SetAudible(mode == "Audible click");
                    SetMetronomeStatus("Metronome stopped. Press Start when ready.");
                }));
            metronomeButton = ActionButton("Start metronome", async () =>
            {
                if (metronomeState.Running || metronomeState.Starting) StopMetronome();
                else await StartMetronome();
            });
            controls.Children.Add(metronomeButton);
            group.Children.Add(controls);
            beatText = Label("Beat -- / 4", 22);
            AutomationProperties.SetName(beatText, "Visual beat count, grouped in fours. Not announced every beat.");
            group.Children.Add(beatText);
            metronomeStatus = StatusLabel("Metronome stopped. Press Start when ready.", 13);
            group.Children.Add(metronomeStatus);
            group.Children.Add(Label("30-240 BPM. One click per beat; count in fours. Start slowly, then adjust when comfortable. Audible clicks and microphone listening cannot run together; use Visual only with the microphone. This is timing guidance, not rhythm grading.", 12));
            panel.Children.Add(group);
            UpdateMetronomeButton();
            if (!beatTimerAttached) { beatTimer.Tick += UpdateMetronomeBeat; beatTimerAttached = true; }
        }
        private string RunningMetronomeText()
        {
            return (metronomeState.Audible ? "Click running" : "Visual beats running") +
                " at " + metronomeState.Tempo + " BPM. No rhythm or mastery credit is awarded.";
        }
        private void SetMetronomeStatus(string message)
        {
            if (metronomeStatus != null) SetStatus(metronomeStatus, message);
        }
        private void UpdateMetronomeButton()
        {
            if (metronomeButton == null) return;
            string text = metronomeState.Starting ? "Cancel metronome" :
                metronomeState.Running ? "Stop metronome" : "Start metronome";
            metronomeButton.Content = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap };
            AutomationProperties.SetName(metronomeButton, text);
            int tempo;
            metronomeButton.IsEnabled = metronomeState.Running || metronomeState.Starting ||
                tempoInput != null && MetronomeClock.TryTempo(tempoInput.Text, out tempo);
        }
        private async Task StartMetronome()
        {
            if (!metronomeState.SetTempo(tempoInput.Text))
            {
                SetMetronomeStatus(metronomeState.Error); UpdateMetronomeButton(); return;
            }
            if (!metronomeState.Begin(microphone != null || startingMicrophone))
            {
                SetMetronomeStatus(metronomeState.Error); return;
            }
            UpdateMetronomeButton();
            if (!metronomeState.Audible)
            {
                visualBeat.SetTempo(metronomeState.Tempo); visualBeat.Start();
                visualSamples = 0; displayedBeat = -1; beatClock.Restart();
                metronomeState.Ready(); beatTimer.Start();
                SetMetronomeStatus(RunningMetronomeText()); UpdateMetronomeButton();
                return;
            }
            var output = new Metronome(); metronome = output;
            clickTailGuard.Arm();
            output.SetTempo(metronomeState.Tempo);
            output.Failed += message =>
            {
                var ignored = Dispatcher.RunAsync(CoreDispatcherPriority.Normal, () =>
                {
                    if (metronome != output) return;
                    StopMetronome(message); metronomeState.Fail(message);
                });
            };
            SetMetronomeStatus("Starting local click audio...");
            try
            {
                await output.StartAsync();
                if (metronome != output) return;
                metronomeState.Ready(); displayedBeat = -1; beatTimer.Start();
                SetMetronomeStatus(RunningMetronomeText());
            }
            catch (Exception ex) when (ex is COMException || ex is InvalidOperationException ||
                ex is ObjectDisposedException || ex is UnauthorizedAccessException)
            {
                if (metronome == output)
                {
                    string message = "Metronome could not start: " + ex.Message + " Playback stopped. Try Visual only.";
                    StopMetronome(message); metronomeState.Fail(message);
                }
            }
            finally { UpdateMetronomeButton(); }
        }
        public void StopMetronome(string message = "Metronome stopped. Press Start when ready.")
        {
            metronomeState.Stop(); beatTimer.Stop(); beatClock.Stop(); visualBeat.Stop();
            var old = metronome; metronome = null;
            try { if (old != null) old.Dispose(); }
            catch (Exception ex) when (ex is COMException || ex is InvalidOperationException || ex is ObjectDisposedException)
            {
                message = "Metronome audio cleanup error: " + ex.Message;
                metronomeState.Fail(message);
            }
            if (beatText != null) beatText.Text = "Beat -- / 4";
            SetMetronomeStatus(message); UpdateMetronomeButton();
        }
        private void UpdateMetronomeBeat(object sender, object args)
        {
            if (!metronomeState.Running) return;
            long beats;
            if (metronomeState.Audible)
            {
                if (metronome == null) return;
                beats = metronome.Beats;
            }
            else
            {
                long samples = (long)(beatClock.Elapsed.TotalSeconds * MetronomeClock.SampleRate);
                visualBeat.Advance(samples - visualSamples); visualSamples = samples;
                beats = visualBeat.Beats;
            }
            if (beats == displayedBeat) return;
            displayedBeat = beats;
            beatText.Text = beats == 0 ? "Beat -- / 4" : "Beat " + ((beats - 1) % 4 + 1) + " / 4";
        }
        private static bool HasLessonMetronome(string topic)
        {
            return topic == "Scales" || topic == "Arpeggios" || topic == "Voicings" ||
                topic == "Dominant" || topic == "Diminished" || topic == "Extensions";
        }
    }
}
