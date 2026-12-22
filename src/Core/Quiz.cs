using System;
using System.Linq;

namespace GuitarCoach.Core
{
    public sealed class Question
    {
        public string Id = Guid.NewGuid().ToString();
        public string Prompt, Answer, Explanation, Topic, Kind, Root, Family;
        public string[] Options;
    }
    public static class Quiz
    {
        public static Question Create(Random random, string topic, string root, Pattern chord)
        {
            var q = new Question { Root = root, Topic = topic, Family = "", Kind = "theory" };
            string[] chordNotes = Music.Notes(root, chord);
            if (topic == "Chord tones" || topic == "Inversions")
            {
                q.Family = chord.Family;
                bool inversion = chord.Family != "power" && (topic == "Inversions" || random.Next(2) == 0);
                int index = random.Next(inversion ? Math.Min(4, chordNotes.Length) : chordNotes.Length);
                q.Kind = inversion ? "inversion" : "tones";
                q.Prompt = inversion ? "What is the bass note of " + root + " " + chord.Name + " in " + new[] { "root position", "first inversion", "second inversion", "third inversion" }[index] + "?" :
                    "Which note is degree " + chord.Degrees[index] + " of " + root + " " + chord.Name + "?";
                q.Answer = chordNotes[index];
                q.Explanation = root + " " + chord.Name + " = " + string.Join(" - ", chordNotes) + " (" + string.Join(" - ", chord.Degrees) + "). Inversions change the bass, not the chord's pitch classes.";
            }
            else if (topic == "Dominant" || topic == "Diminished" || topic == "Sevenths")
            {
                string degree = topic == "Dominant" ? "b7" : topic == "Diminished" ? "b5" : random.Next(2) == 0 ? "b7" : "bb7";
                q.Prompt = "Name the " + degree + " above " + root + (degree == "bb7" ? " (fully diminished seventh)." : degree == "b5" ? " (diminished fifth)." : " (minor seventh, as in a dominant 7).");
                q.Answer = Music.Notes(root, new Pattern("Degree", degree))[0];
                q.Explanation = "Degree " + degree + " is " + Music.DegreeSemitones(degree) + " semitones above " + root + ". b7 and bb7 differ by one semitone. Correct spelling preserves the interval's letter name.";
            }
            else if (topic == "Keys")
            {
                var key = Music.Keys.First(k => !k.Minor && Music.PitchClass(k.Root) == Music.PitchClass(root));
                if (random.Next(2) == 0)
                {
                    q.Prompt = "Which minor key shares the signature of " + key.Name + "?";
                    q.Answer = Music.Keys[Array.IndexOf(Music.Keys, key) + 12].Root;
                    q.Explanation = "The relative minor starts on degree 6: " + q.Answer + ". Both keys share " + key.SignatureText.ToLowerInvariant() + ", but not the tonic.";
                }
                else
                {
                    q.Prompt = "What is the signature of " + key.Name + "?"; q.Answer = key.SignatureText;
                    q.Explanation = key.Name + ": " + string.Join(" ", key.Notes);
                    q.Options = Music.Keys.Take(12).Select(k => k.SignatureText).Distinct().Where(s => s != q.Answer).OrderBy(_ => random.Next()).Take(3).Concat(new[] { q.Answer }).OrderBy(_ => random.Next()).ToArray();
                }
            }
            else if (topic == "Fretboard")
            {
                int s = random.Next(6), fret = random.Next(13);
                q.Prompt = "What note is on string " + (6 - s) + " (" + Music.MidiName(Music.OpenMidi[s]) + "), fret " + fret + "?";
                q.Answer = Music.Chromatic[Music.Mod(Music.OpenMidi[s] + fret)];
                q.Explanation = "Each fret raises pitch by a semitone. Open " + Music.MidiName(Music.OpenMidi[s]) + " + " + fret + " semitones = " + Music.MidiName(Music.OpenMidi[s] + fret) + ".";
            }
            else
            {
                var pattern = topic == "Scales" ? Music.Scales[random.Next(Music.Scales.Length)] : new Pattern("Intervals", "1 b3 3 4 5 b7 7");
                int i = random.Next(1, pattern.Degrees.Length);
                q.Prompt = topic == "Scales" ? "Name degree " + pattern.Degrees[i] + " of " + root + " " + pattern.Name + "." : "What note is degree " + pattern.Degrees[i] + " above " + root + "?";
                q.Answer = Music.Notes(root, pattern)[i];
                q.Explanation = root + " " + pattern.Name + ": " + string.Join(" ", Music.Notes(root, pattern)) + ". Formula: " + string.Join(" ", pattern.Degrees);
            }
            if (q.Options == null)
            {
                int correctPc = Music.PitchClass(q.Answer);
                q.Options = Music.Chromatic.Where(n => Music.PitchClass(n) != correctPc).OrderBy(_ => random.Next()).Take(3).Concat(new[] { q.Answer }).OrderBy(_ => random.Next()).ToArray();
            }
            return q;
        }
    }
}
