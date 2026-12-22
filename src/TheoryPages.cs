using System;
using System.Linq;
using GuitarCoach.Core;
using GuitarCoach.Controls;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Shapes;
using Windows.UI.Xaml.Media;

namespace GuitarCoach
{
    public sealed partial class MainPage
    {
        private string root = "C";
        private Pattern selectedPattern = Music.Scales[0];
        private bool showDegrees;
        private string lab = "Circle of fifths";
        private string keyFinderChords = "Am F C G", keyFinderCenter = "";

        private static ComboBox Choice(string name, string[] items, string selected, Action<string> changed, string help = null)
        {
            var combo = new ComboBox { Header = name, ItemsSource = items, SelectedItem = selected };
            Windows.UI.Xaml.Automation.AutomationProperties.SetName(combo, name);
            if (help != null) SupplementalHelp(combo, help);
            combo.SelectionChanged += (s, e) => { if (combo.SelectedItem != null) changed((string)combo.SelectedItem); };
            return combo;
        }
        private static FlowPanel Row()
        {
            return new FlowPanel { Margin = new Thickness(0, 4, 0, 8) };
        }
        private void ShowTheory()
        {
            var row = Row();
            foreach (string section in new[] { "Circle of fifths", "Fretboard", "Scales & arpeggios", "Key finder", "Chord voicings" })
            {
                string target = section;
                var b = ActionButton(section, () => { lab = target; Navigate("Theory lab"); });
                if (lab == section) b.Background = Brush(22, 104, 92);
                row.Children.Add(b);
            }
            PageContent.Children.Add(row);
            switch (lab)
            {
                case "Circle of fifths": ShowCircle(); break;
                case "Key finder": ShowKeyFinder(); break;
                case "Chord voicings": ShowVoicings(); break;
                default: ShowScales(); break;
            }
        }
        private void ShowCircle()
        {
            var key = Music.Keys.FirstOrDefault(k => k.Root == root && !k.Minor) ?? Music.Keys[0];
            var card = Card("The circle of fifths", "Clockwise: add a sharp. Counterclockwise: add a flat. Select a major key to see its relative minor.");
            card.Children.Add(CircleDiagram(key, value => { root = value; Navigate("Theory lab"); }));
            int idx = Array.IndexOf(Music.Keys, key);
            var detail = Card(key.Name + " / " + Music.Keys[idx + 12].Name, key.SignatureText);
            detail.Children.Add(Label("Notes: " + string.Join("  ", key.Notes), 20));
            detail.Children.Add(Label("Diatonic triads: " + string.Join("  ", key.Chords), 19));
            detail.Children.Add(Label("Relative minor triads: " + string.Join("  ", Music.Keys[idx + 12].Chords)));
            detail.Children.Add(PrimaryButton("Quiz key signatures", () => OpenQuiz("Keys")));
            detail.Children.Add(new Disclosure("key relationships", Label("Neighbors: " + Music.Keys[(idx + 11) % 12].Name + " and " + Music.Keys[(idx + 1) % 12].Name + ". Each shares six notes with " + key.Name + ". Relative keys share all seven notes but a different tonic."), key.Name));
        }
        private UIElement CircleDiagram(Key key, Action<string> select = null)
        {
            var canvas = new Canvas { Width = 430, Height = 410, HorizontalAlignment = HorizontalAlignment.Center };
            canvas.Children.Add(new Ellipse { Width = 285, Height = 285, Stroke = Brush(55, 84, 99), StrokeThickness = 2, Margin = new Thickness(72, 60, 0, 0) });
            for (int i = 0; i < 12; i++)
            {
                var k = Music.Keys[i]; var minor = Music.Keys[i + 12];
                FrameworkElement item;
                if (select != null)
                {
                    var button = ActionButton(k.Root + "\n" + minor.Root + "m", () => select(k.Root));
                    button.Width = 66; button.Height = 62; button.Padding = new Thickness(2);
                    if (k == key) button.Background = Brush(25, 117, 101);
                    item = button;
                }
                else
                {
                    var text = Label(k.Root + "\n" + minor.Root + "m", 15);
                    text.TextAlignment = TextAlignment.Center; text.Margin = new Thickness(0);
                    item = new Border { Width = 66, Height = 62, Padding = new Thickness(2, 8, 2, 2),
                        Background = k == key ? Brush(25, 117, 101) : Brush(41, 70, 83), CornerRadius = new CornerRadius(7), Child = text };
                }
                double angle = i * Math.PI / 6 - Math.PI / 2;
                Canvas.SetLeft(item, 182 + 170 * Math.Cos(angle)); Canvas.SetTop(item, 174 + 170 * Math.Sin(angle));
                canvas.Children.Add(item);
            }
            var center = Label("FIFTHS\nmajor / relative minor", 16);
            center.TextAlignment = TextAlignment.Center; center.Width = 170;
            Canvas.SetLeft(center, 130); Canvas.SetTop(center, 174); canvas.Children.Add(center);
            return new Viewbox { Child = canvas, MaxHeight = 430, Stretch = Stretch.Uniform };
        }
        private void ShowScales()
        {
            var card = Card(lab == "Fretboard" ? "A map, not a maze." : "Build it. Name it. Play it.", "Standard tuning / low E to high E / roots in amber. Diagram reads high E on top.");
            var controls = Row();
            controls.Children.Add(Choice("Root", Music.Roots, root, value => { root = value; Navigate("Theory lab"); }));
            var patterns = Music.Scales.Concat(Music.Chords).ToArray();
            controls.Children.Add(Choice("Scale / arpeggio", patterns.Select(p => p.Name).ToArray(), selectedPattern.Name,
                value => { selectedPattern = patterns.First(p => p.Name == value); Navigate("Theory lab"); }));
            controls.Children.Add(ActionButton(showDegrees ? "Show note names" : "Show scale degrees", () => { showDegrees = !showDegrees; Navigate("Theory lab"); },
                "A scale degree describes a note's relationship to the root, such as 1, b3 or 5."));
            card.Children.Add(controls);
            if (Music.Chords.Contains(selectedPattern) && !store.Data.IsUnlocked(root, selectedPattern))
            {
                card.Children.Add(Label("LOCKED / " + store.Data.UnlockReason(root, selectedPattern)));
                card.Children.Add(ActionButton("Build chord mastery", () => OpenQuiz("Chord tones"))); return;
            }
            var notes = Music.Notes(root, selectedPattern);
            card.Children.Add(Label("Formula  " + string.Join(" - ", selectedPattern.Degrees), 19));
            card.Children.Add(Label("Notes  " + string.Join("  ", notes), 22));
            var buttons = Row();
            buttons.Children.Add(PrimaryButton("Play this pattern", () => OpenPlay(selectedPattern)));
            buttons.Children.Add(ActionButton("Note / interval quiz", () => OpenQuiz("Intervals")));
            card.Children.Add(buttons);
            AddMetronome(card);
            card.Children.Add(Fretboard(root, selectedPattern));
            int rootMidi = 40 + Music.Mod(Music.PitchClass(root) - 40);
            card.Children.Add(Label((selectedPattern.Steps.Last() > 12 ? "Playable formula route" : "Playable one-octave route") + " (string / fret): " + string.Join("  >  ", selectedPattern.Steps.Concat(new[] { 12 }).Select(step =>
            {
                int midi = rootMidi + step;
                int s = Enumerable.Range(0, 6).Where(i => Music.OpenMidi[i] <= midi).Last();
                return (6 - s) + "/" + (midi - Music.OpenMidi[s]);
            }))));
            card.Children.Add(Label("Use any comfortable fingers; a diagram locates pitches, not fingering or technique. Quiz sequences match pitch class, so you may choose another octave."));
            card.Children.Add(new Disclosure("how to read scale degrees", Label("The root is degree 1. Other degrees describe intervals above it: a major third is 3, a minor third is b3, and a perfect fifth is 5. Show note names returns to pitches such as C, Eb and G."), "Fretboard labels"));
        }
        private UIElement Fretboard(string tonic, Pattern pattern, Voicing voicing = null, FretNote[] positions = null)
        {
            var panel = new StackPanel();
            int lastFret = positions == null ? 12 : Math.Max(12, positions.Max(n => n.Fret));
            var grid = new Grid { MinWidth = Math.Max(750, 56 + lastFret * 52) };
            for (int f = 0; f <= lastFret; f++) grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(f == 0 ? 56 : 52) });
            for (int s = 0; s < 7; s++) grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(42) });
            var notes = Music.Notes(tonic, pattern);
            for (int f = 0; f <= lastFret; f++)
            {
                var head = Label(f == 0 ? "OPEN" : f.ToString(), 11); head.TextAlignment = TextAlignment.Center;
                Grid.SetColumn(head, f); grid.Children.Add(head);
                for (int row = 1; row <= 6; row++)
                {
                    int s = 6 - row, pc = Music.Mod(Music.OpenMidi[s] + f);
                    int degree = Array.IndexOf(pattern.Steps.Select(n => Music.Mod(n + Music.PitchClass(tonic))).ToArray(), pc);
                    bool active = degree >= 0 && (voicing == null || voicing.Frets[s] == f) &&
                        (positions == null || positions.Any(n => n.StringIndex == s && n.Fret == f));
                    var box = new Border { BorderBrush = Brush(65, 87, 100), BorderThickness = new Thickness(0, 0, 1, 1), Padding = new Thickness(2), Background = active ? (degree == 0 ? Brush(109, 80, 36) : Brush(24, 91, 82)) : Brush(20, 36, 45) };
                    var text = Label(active ? (showDegrees ? pattern.Degrees[degree] : notes[degree]) : (f == 0 ? Music.MidiName(Music.OpenMidi[s]) : ""), 13);
                    text.TextAlignment = TextAlignment.Center; text.VerticalAlignment = VerticalAlignment.Center; text.Margin = new Thickness(0);
                    box.Child = text; Grid.SetRow(box, row); Grid.SetColumn(box, f); grid.Children.Add(box);
                }
            }
            panel.Children.Add(new ScrollViewer { Content = grid, HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollMode = ScrollMode.Enabled, VerticalScrollMode = ScrollMode.Disabled });
            panel.Children.Add(Label("Strings top to bottom: 1 high E, B, G, D, A, 6 low E. Frets 0-" + lastFret + "; each dot is a playable pitch.", 12));
            return panel;
        }
        private void ShowKeyFinder()
        {
            var card = Card("Where does this progression feel at home?", "Chord-symbol analysis, not song-recording analysis. Borrowed chords and relative keys can make several answers valid.");
            var input = new TextBox { Header = "Chords (space or comma separated)", Text = keyFinderChords, PlaceholderText = "C Am F G7" };
            var center = new TextBox { Header = "Optional tonal-center note", Text = keyFinderCenter, PlaceholderText = "A (not a chord symbol)" };
            input.TextChanged += (s, e) => keyFinderChords = input.Text;
            center.TextChanged += (s, e) => keyFinderCenter = center.Text;
            var results = new StackPanel();
            var resultStatus = StatusLabel("");
            resultStatus.Visibility = Visibility.Collapsed;
            card.Children.Add(input); card.Children.Add(center);
            card.Children.Add(PrimaryButton("Find candidate keys", () =>
            {
                results.Children.Clear();
                resultStatus.Visibility = Visibility.Visible;
                try
                {
                    var candidates = Music.IdentifyKeys(input.Text, center.Text);
                    foreach (var candidate in candidates)
                        results.Children.Add(Label(candidate.Key.Name + " / " + candidate.Key.SignatureText + "\n" + candidate.Reason + "\nDiatonic chords: " + string.Join(" ", candidate.Key.Chords)));
                    results.Children.Add(Label("Ties are intentional. Sing each candidate tonic and test a cadence. This uses major/natural-minor collections, not a full harmonic analysis; harmonic minor, modal mixture and modulation may explain outside notes."));
                    SetStatus(resultStatus, "Candidate keys are shown below. Several answers can be valid.");
                }
                catch (ArgumentException ex) { SetStatus(resultStatus, "Check the chord input: " + ex.Message); }
            }));
            card.Children.Add(resultStatus);
            card.Children.Add(results);
        }
        private int stringSet = 3, minVoicingFret, inversion = -1;
        private string compareRoot = "F";
        private Pattern voicingChord = Music.Chords[0];
        private void ShowVoicings()
        {
            var card = Card("Less grip. More music.", "Power chords, movable triads, inversions and compact high-fret fragments. Fret numbers are low E through high E; x means mute.");
            var controls = Row();
            controls.Children.Add(Choice("Root", Music.Roots, root, v => { root = v; Navigate("Theory lab"); }));
            controls.Children.Add(Choice("Chord family", Music.Chords.Select(c => c.Name).ToArray(), voicingChord.Name, v => { voicingChord = Music.Chords.First(c => c.Name == v); Navigate("Theory lab"); }));
            int toneCount = Math.Min(4, voicingChord.Steps.Length);
            stringSet = Math.Min(stringSet, 6 - toneCount);
            string[] sets = Enumerable.Range(0, 7 - toneCount).Select(s => "Strings " + (6 - s) + "-" + (7 - s - toneCount)).ToArray();
            controls.Children.Add(Choice("String set (6 = low E)", sets, sets[stringSet], v => { stringSet = Array.IndexOf(sets, v); Navigate("Theory lab"); }));
            controls.Children.Add(Choice("Position", new[] { "All positions", "High frets (8+)" }, minVoicingFret == 0 ? "All positions" : "High frets (8+)", v => { minVoicingFret = v.StartsWith("High") ? 8 : 0; Navigate("Theory lab"); }));
            if (inversion >= voicingChord.Degrees.Length) inversion = -1;
            string[] bassOptions = new[] { "Any bass" }.Concat(voicingChord.Degrees.Select(d => "Degree " + d + " in bass")).ToArray();
            controls.Children.Add(Choice("Bass / inversion", bassOptions, bassOptions[inversion + 1], v => { inversion = Array.IndexOf(bassOptions, v) - 1; Navigate("Theory lab"); },
                "The bass is the lowest sounding note. Changing it can create an inversion without changing the chord's pitch classes."));
            controls.Children.Add(Choice("Compare next root", Music.Roots, compareRoot, v => { compareRoot = v; Navigate("Theory lab"); }));
            card.Children.Add(controls);
            if (!store.Data.IsUnlocked(root, voicingChord))
            {
                card.Children.Add(Label("LOCKED / " + store.Data.UnlockReason(root, voicingChord)));
                card.Children.Add(ActionButton("Build chord mastery", () => OpenQuiz("Chord tones"))); return;
            }
            var names = Music.Notes(root, voicingChord);
            card.Children.Add(Label(string.Join(" - ", voicingChord.Degrees) + " / " + string.Join(" ", names), 22));
            card.Children.Add(PrimaryButton("Quiz chord tones & inversions", () => OpenQuiz("Chord tones")));
            card.Children.Add(new Disclosure("why these voicings work", Label(voicingChord.Family == "power" ? "Root + fifth, no third: neither major nor minor. Let the song supply the quality." :
                "The bass is the lowest sounding note and determines inversion. These partial CAGED-related shapes keep only useful voices; they do not require a full barre shape. Extensions may be omitted from a compact grip; read the sounding tones below."), root + " " + voicingChord.Name));
            var positions = Music.Voicings(root, voicingChord, stringSet, minVoicingFret, inversion);
            if (positions.Count == 0) card.Children.Add(Label("No compact voicing fits these filters. Try another string set, any inversion or a lower position."));
            Voicing previous = null;
            foreach (var v in positions.Take(4))
            {
                var frets = string.Join("  ", v.Frets.Select(f => f < 0 ? "x" : f.ToString()));
                string[] degrees = v.Midi.Select(n => voicingChord.Degrees[Array.IndexOf(voicingChord.Steps.Select(step => Music.Mod(step + Music.PitchClass(root))).ToArray(), Music.Mod(n))]).ToArray();
                string sounding = string.Join("  ", v.Midi.Select((n, i) => names[Array.IndexOf(voicingChord.Degrees, degrees[i])] + (n / 12 - 1) + " (" + degrees[i] + ")"));
                card.Children.Add(Label("Frets  " + frets + "\nSounding: " + sounding + "\nBass: " + Music.MidiName(v.Bass) + " / omitted degrees: " + string.Join(", ", voicingChord.Degrees.Except(degrees).DefaultIfEmpty("none")), 17));
                card.Children.Add(VoicingDiagram(v, root, voicingChord));
                if (previous != null)
                {
                    int motion = previous.Midi.Zip(v.Midi, (a, b) => Math.Abs(a - b)).Sum();
                    card.Children.Add(Label("From previous grip: " + motion + " total semitones of voice movement on these strings. Compare nearby grips to economize movement, not just slide a full barre.", 12));
                }
                previous = v;
                var next = Music.Voicings(compareRoot, voicingChord, stringSet, minVoicingFret, -1)
                    .OrderBy(n => n.Midi.Zip(v.Midi, (a, b) => Math.Abs(a - b)).Sum()).FirstOrDefault();
                if (next != null && store.Data.IsUnlocked(compareRoot, voicingChord))
                    card.Children.Add(Label("Try " + root + " -> " + compareRoot + " (" + voicingChord.Name + "): next frets " +
                        string.Join(" ", next.Frets.Select(f => f < 0 ? "x" : f.ToString())) + " / " +
                        next.Midi.Zip(v.Midi, (a, b) => Math.Abs(a - b)).Sum() +
                        " total semitones of movement. Keep common voices still where possible; this compares nearby candidates, not every possible guitar voicing.", 13));
            }
            card.Children.Add(Label("For dominant 11, the displayed partial grip omits the major third to avoid a 3/11 clash. Its dominant identity depends on harmonic context; alone it can sound suspended.", 12));
        }
        private UIElement VoicingDiagram(Voicing v, string tonic, Pattern pattern)
        {
            var grid = new Grid { Width = 330, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 0, 0, 16) };
            for (int s = 0; s < 6; s++) grid.ColumnDefinitions.Add(new ColumnDefinition());
            for (int r = 0; r < 6; r++) grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(28) });
            int start = Math.Max(1, v.Position);
            for (int s = 0; s < 6; s++)
            {
                var top = Label(v.Frets[s] < 0 ? "x" : v.Frets[s] == 0 ? "o" : " ", 13); top.TextAlignment = TextAlignment.Center;
                Grid.SetColumn(top, s); grid.Children.Add(top);
                for (int r = 1; r <= 5; r++)
                {
                    var box = new Border { BorderBrush = Brush(87, 117, 133), BorderThickness = new Thickness(1, 0, 0, 1) };
                    if (v.Frets[s] == start + r - 1) box.Child = new Ellipse { Width = 17, Height = 17, Fill = Brush(101, 224, 193) };
                    Grid.SetColumn(box, s); Grid.SetRow(box, r); grid.Children.Add(box);
                }
            }
            Windows.UI.Xaml.Automation.AutomationProperties.SetName(grid, "Chord diagram, start fret " + start + ", low E to high E: " + string.Join(" ", v.Frets));
            var panel = new StackPanel(); panel.Children.Add(Label("Start fret " + start + " / low E at left", 12)); panel.Children.Add(grid); return panel;
        }
    }
}
