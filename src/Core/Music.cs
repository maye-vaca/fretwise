using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace GuitarCoach.Core
{
    public sealed class Pattern
    {
        public string Name { get; private set; }
        public string[] Degrees { get; private set; }
        public int[] Steps { get; private set; }
        public string Family { get; private set; }
        public Pattern(string name, string formula, string family = "")
        {
            Name = name; Degrees = formula.Split(' ');
            Steps = Degrees.Select(Music.DegreeSemitones).ToArray(); Family = family;
        }
        public override string ToString() { return Name; }
    }
    public sealed class Key
    {
        public string Root;
        public bool Minor;
        public int Signature;
        public string Name { get { return Root + (Minor ? " minor" : " major"); } }
        public string SignatureText { get { return Signature == 0 ? "No sharps or flats" : Math.Abs(Signature) + (Signature > 0 ? " sharp" : " flat") + (Math.Abs(Signature) == 1 ? "" : "s"); } }
        public string[] Notes { get { return Music.Notes(Root, Minor ? Music.Scales[1] : Music.Scales[0]); } }
        public string[] Chords
        {
            get
            {
                var suffix = Minor ? new[] { "m", "dim", "", "m", "m", "", "" } : new[] { "", "m", "m", "", "", "m", "dim" };
                return Notes.Select((n, i) => n + suffix[i]).ToArray();
            }
        }
        public override string ToString() { return Name; }
    }
    public sealed class KeyCandidate
    {
        public Key Key;
        public int Matching, Total, Center;
        public string Reason;
    }
    public sealed class Voicing
    {
        // Low E through high E; -1 is muted.
        public int[] Frets;
        public int[] Midi { get { return Frets.Select((f, s) => f < 0 ? -1 : Music.OpenMidi[s] + f).Where(n => n >= 0).ToArray(); } }
        public int Bass { get { return Midi.Min(); } }
        public int Position { get { return Frets.Where(f => f >= 0).Min(); } }
    }
    public static class Music
    {
        public static readonly int[] OpenMidi = { 40, 45, 50, 55, 59, 64 };
        public static readonly string[] Chromatic = { "C", "C#", "D", "Eb", "E", "F", "F#", "G", "Ab", "A", "Bb", "B" };
        public static readonly string[] Roots = { "C", "Db", "D", "Eb", "E", "F", "F#", "G", "Ab", "A", "Bb", "B" };
        public static readonly Pattern[] Scales =
        {
            new Pattern("Major", "1 2 3 4 5 6 7"), new Pattern("Natural minor", "1 2 b3 4 5 b6 b7"),
            new Pattern("Major pentatonic", "1 2 3 5 6"), new Pattern("Minor pentatonic", "1 b3 4 5 b7")
        };
        public static readonly Pattern[] Chords =
        {
            new Pattern("Major triad", "1 3 5", "major"), new Pattern("Minor triad", "1 b3 5", "minor"),
            new Pattern("Power chord", "1 5", "power"),
            new Pattern("Major 7", "1 3 5 7", "maj7"), new Pattern("Minor 7", "1 b3 5 b7", "m7"),
            new Pattern("Dominant 7", "1 3 5 b7", "dom7"), new Pattern("Diminished triad", "1 b3 b5", "dim"),
            new Pattern("Half-diminished 7", "1 b3 b5 b7", "m7b5"), new Pattern("Diminished 7", "1 b3 b5 bb7", "dim7"),
            new Pattern("Major 9", "1 3 5 7 9", "maj9"), new Pattern("Major 13", "1 3 5 7 9 13", "maj13"),
            new Pattern("Minor 9", "1 b3 5 b7 9", "m9"), new Pattern("Minor 11", "1 b3 5 b7 9 11", "m11"),
            new Pattern("Minor 13", "1 b3 5 b7 9 11 13", "m13"), new Pattern("Minor (major 7)", "1 b3 5 7", "mMaj7"),
            new Pattern("Dominant 9", "1 3 5 b7 9", "dom9"), new Pattern("Dominant 11", "1 3 5 b7 9 11", "dom11"),
            new Pattern("Dominant 13", "1 3 5 b7 9 13", "dom13"),
            new Pattern("Dominant 7 b9", "1 3 5 b7 b9", "dom7b9"),
            new Pattern("Dominant 7 #9", "1 3 5 b7 #9", "dom7#9")
        };
        public static readonly Key[] Keys = MakeKeys();
        private static Key[] MakeKeys()
        {
            string[] major = { "C", "G", "D", "A", "E", "B", "F#", "Db", "Ab", "Eb", "Bb", "F" };
            string[] minor = { "A", "E", "B", "F#", "C#", "G#", "D#", "Bb", "F", "C", "G", "D" };
            int[] sig = { 0, 1, 2, 3, 4, 5, 6, -5, -4, -3, -2, -1 };
            return major.Select((n, i) => new Key { Root = n, Signature = sig[i] }).Concat(minor.Select((n, i) => new Key { Root = n, Minor = true, Signature = sig[i] })).ToArray();
        }
        public static int Mod(int n, int d = 12) { return (n % d + d) % d; }
        public static int PitchClass(string name)
        {
            if (string.IsNullOrEmpty(name) || !"ABCDEFG".Contains(name[0].ToString())) throw new ArgumentException("Use note names A-G with # or b.");
            int value = new[] { 9, 11, 0, 2, 4, 5, 7 }[name[0] - 'A'];
            foreach (char c in name.Skip(1))
            {
                if (c == '#') value++; else if (c == 'b') value--; else throw new ArgumentException("Invalid note: " + name);
            }
            return Mod(value);
        }
        public static int DegreeSemitones(string degree)
        {
            var m = Regex.Match(degree, @"^([b#]*)([1-9]|1[0-3])$");
            if (!m.Success) throw new ArgumentException("Invalid degree: " + degree);
            int d = int.Parse(m.Groups[2].Value) - 1;
            return new[] { 0, 2, 4, 5, 7, 9, 11 }[d % 7] + 12 * (d / 7) + m.Groups[1].Value.Sum(c => c == '#' ? 1 : -1);
        }
        public static string[] Notes(string root, Pattern pattern)
        {
            string letters = "CDEFGAB";
            int start = letters.IndexOf(root[0]);
            int pc = PitchClass(root);
            return pattern.Degrees.Select((d, i) =>
            {
                int degree = int.Parse(Regex.Match(d, @"\d+").Value) - 1;
                string letter = letters[(start + degree) % 7].ToString();
                int delta = Mod(pc + pattern.Steps[i] - PitchClass(letter));
                if (delta > 6) delta -= 12;
                return letter + new string(delta < 0 ? 'b' : '#', Math.Abs(delta));
            }).ToArray();
        }
        public static string MidiName(int midi) { return Chromatic[Mod(midi)] + (midi / 12 - 1); }
        public static double Frequency(int midi) { return 440 * Math.Pow(2, (midi - 69) / 12.0); }
        public static int NearestMidi(double hz) { return (int)Math.Round(69 + 12 * Math.Log(hz / 440, 2)); }
        public static double Cents(double hz, int midi) { return 1200 * Math.Log(hz / Frequency(midi), 2); }

        public static List<KeyCandidate> IdentifyKeys(string input, string center)
        {
            var tokens = input.Split(new[] { ' ', ',', ';', '\t', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            if (tokens.Length == 0) throw new ArgumentException("Enter a few chord symbols, for example Am F C G.");
            var tones = new List<int>();
            foreach (string token in tokens)
            {
                var match = Regex.Match(token, @"^([A-G](?:#|b)?)(maj7|maj9|maj13|mMaj7|m7b5|dim7|dim|m13|m11|m9|m7|m|13|11|9|7|5|sus2|sus4)?(?:/([A-G](?:#|b)?))?$");
                if (!match.Success) throw new ArgumentException("Unsupported chord '" + token + "'. Use symbols such as C, F#m, Bbmaj7, Bm7b5, G7 or Dsus4.");
                string suffix = match.Groups[2].Value;
                string formula = suffix == "sus2" ? "1 2 5" : suffix == "sus4" ? "1 4 5" : null;
                int index = suffix == "m" ? 1 : suffix == "5" ? 2 : suffix == "maj7" ? 3 : suffix == "m7" ? 4 : suffix == "7" ? 5 : suffix == "dim" ? 6 : suffix == "m7b5" ? 7 : suffix == "dim7" ? 8 : suffix == "maj9" ? 9 : suffix == "maj13" ? 10 : suffix == "m9" ? 11 : suffix == "m11" ? 12 : suffix == "m13" ? 13 : suffix == "mMaj7" ? 14 : suffix == "9" ? 15 : suffix == "11" ? 16 : suffix == "13" ? 17 : 0;
                var pattern = formula == null ? Chords[index] : new Pattern("Suspended", formula);
                tones.AddRange(pattern.Steps.Select(n => Mod(n + PitchClass(match.Groups[1].Value))));
                if (match.Groups[3].Success) tones.Add(PitchClass(match.Groups[3].Value));
            }
            int? centerPc = string.IsNullOrWhiteSpace(center) ? (int?)null : PitchClass(center.Trim());
            return Keys.Select(k =>
            {
                var pcs = k.Notes.Select(PitchClass).ToArray();
                int matching = tones.Count(n => pcs.Contains(n));
                int centerFit = centerPc.HasValue && PitchClass(k.Root) == centerPc.Value ? 1 : 0;
                return new KeyCandidate { Key = k, Matching = matching, Total = tones.Count, Center = centerFit,
                    Reason = matching + "/" + tones.Count + " chord tones fit. " + (centerFit == 1 ? "Your tonal-center clue supports this tonic." : "Listen for this tonic as a point of rest.") };
            }).OrderByDescending(k => k.Matching).ThenByDescending(k => k.Center).Take(6).ToList();
        }

        public static List<Voicing> Voicings(string root, Pattern chord, int firstString, int minFret, int inversion)
        {
            int rootPc = PitchClass(root);
            // Four-note extension grips retain root, third, seventh and highest extension.
            int[] selected = chord.Steps.Length <= 4 ? chord.Steps : new[] { chord.Steps[0], chord.Steps[1], chord.Steps[3], chord.Steps.Last() };
            // Dominant 11 is commonly voiced without the third to avoid the 3/11 clash.
            if (chord.Family == "dom11") selected = new[] { 0, 10, 14, 17 };
            int count = selected.Length;
            firstString = Math.Max(0, Math.Min(6 - count, firstString));
            int[] pcs = selected.Select(n => Mod(rootPc + n)).ToArray();
            var result = new List<Voicing>();
            int bassPc = inversion < 0 ? -1 : Mod(rootPc + chord.Steps[inversion % chord.Steps.Length]);
            SearchVoicing(new int[0], firstString, minFret, pcs, bassPc, result);
            return result.OrderBy(v => v.Position).ThenBy(v => v.Frets.Where(f => f >= 0).Max() - v.Position).Take(8).ToList();
        }
        private static void SearchVoicing(int[] chosen, int first, int min, int[] pcs, int bassPc, List<Voicing> result)
        {
            int s = first + chosen.Length;
            if (chosen.Length == pcs.Length)
            {
                int[] midis = chosen.Select((f, i) => OpenMidi[first + i] + f).ToArray();
                if (midis.Select(n => Mod(n)).Distinct().Count() != pcs.Length) return;
                if (bassPc >= 0 && Mod(midis.Min()) != bassPc) return;
                int[] frets = Enumerable.Repeat(-1, 6).ToArray();
                Array.Copy(chosen, 0, frets, first, chosen.Length);
                result.Add(new Voicing { Frets = frets }); return;
            }
            for (int f = min; f <= 17; f++)
            {
                if (!pcs.Contains(Mod(OpenMidi[s] + f))) continue;
                if (chosen.Length > 0 && Math.Max(chosen.Max(), f) - Math.Min(chosen.Min(), f) > 4) continue;
                SearchVoicing(chosen.Concat(new[] { f }).ToArray(), first, min, pcs, bassPc, result);
            }
        }
    }
}
