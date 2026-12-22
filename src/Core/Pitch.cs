using System;

namespace GuitarCoach.Core
{
    public sealed class PitchReading
    {
        public double Frequency, Confidence, Level;
        public bool Reliable;
        public int Midi { get { return Reliable ? Music.NearestMidi(Frequency) : -1; } }
    }
    public static class PitchDetector
    {
        // YIN difference function and cumulative mean normalization.
        public static PitchReading Analyze(float[] samples, int sampleRate)
        {
            if (sampleRate < 8000 || samples == null || samples.Length < sampleRate / 20)
                throw new ArgumentException("Provide at least 50 ms of audio at 8 kHz or above.");
            double mean = 0, energy = 0;
            foreach (float sample in samples) mean += sample;
            mean /= samples.Length;
            int clipped = 0;
            foreach (float sample in samples) { double centered = sample - mean; energy += centered * centered; if (Math.Abs(sample) > .995) clipped++; }
            double rms = Math.Sqrt(energy / samples.Length);
            var result = new PitchReading { Level = rms };
            if (rms < .006 || clipped > samples.Length / 10) return result;
            int minTau = Math.Max(2, sampleRate / 1200);
            int maxTau = Math.Min(samples.Length / 2 - 1, sampleRate / 65);
            int window = samples.Length - maxTau;
            var norm = new double[maxTau + 1];
            double sum = 0;
            for (int tau = 1; tau <= maxTau; tau++)
            {
                double difference = 0;
                for (int i = 0; i < window; i++)
                {
                    double delta = samples[i] - samples[i + tau]; difference += delta * delta;
                }
                sum += difference;
                norm[tau] = sum <= 1e-20 ? 1 : difference * tau / sum;
            }
            int best = -1;
            for (int tau = minTau; tau < maxTau; tau++)
            {
                if (norm[tau] >= .12) continue;
                while (tau + 1 <= maxTau && norm[tau + 1] < norm[tau]) tau++;
                best = tau; break;
            }
            if (best < 0 || best >= maxTau) return result;
            double a = norm[best - 1], b = norm[best], c = norm[best + 1];
            double denominator = 2 * (2 * b - c - a);
            double shift = Math.Abs(denominator) < 1e-15 ? 0 : (c - a) / denominator;
            double refined = best + Math.Max(-1, Math.Min(1, shift));
            result.Frequency = sampleRate / refined;
            result.Confidence = 1 - b;
            result.Reliable = result.Confidence >= .90 && result.Frequency >= 65 && result.Frequency <= 1200;
            return result;
        }
    }
    public sealed class SequenceGrader
    {
        private readonly int[] expected;
        private readonly bool exactOctave;
        private int candidate = -1, lastAccepted = -1;
        private double stableMs, silenceMs, lastTime = -1, acceptedTime = -10000, previousLevel;
        private bool armed = true;
        public int Position { get; private set; }
        public bool Complete { get { return Position >= expected.Length; } }
        public bool HadWrongNote { get; private set; }
        public string Feedback { get; private set; } = "Play one clean note, then mute before repeating the same note.";
        public SequenceGrader(int[] notes, bool matchOctave)
        {
            if (notes == null || notes.Length == 0) throw new ArgumentException("An exercise needs notes.");
            expected = (int[])notes.Clone(); exactOctave = matchOctave;
        }
        public bool Observe(PitchReading reading, double milliseconds)
        {
            if (Complete) return false;
            double dt = lastTime < 0 ? 0 : Math.Max(0, Math.Min(120, milliseconds - lastTime));
            bool gap = lastTime >= 0 && milliseconds - lastTime > 250;
            lastTime = milliseconds;
            if (gap) { candidate = -1; stableMs = 0; }
            bool quiet = reading.Level < .006;
            if (quiet)
            {
                silenceMs += dt; candidate = -1; stableMs = 0;
                if (silenceMs >= 120) armed = true;
                previousLevel = reading.Level; return false;
            }
            silenceMs = 0;
            bool attack = previousLevel > .006 && reading.Level > previousLevel * 2.2 && milliseconds - acceptedTime >= 300;
            previousLevel = reading.Level;
            if (!reading.Reliable || reading.Confidence < .90 || Math.Abs(Music.Cents(reading.Frequency, reading.Midi)) > 40)
            {
                candidate = -1; stableMs = 0; Feedback = "Pitch uncertain or too far out of tune. Let one note ring clearly."; return false;
            }
            int note = exactOctave ? reading.Midi : Music.Mod(reading.Midi);
            if (note != candidate) { candidate = note; stableMs = 0; }
            else stableMs += dt;
            if (note != lastAccepted || attack) armed = true;
            if (stableMs < 140 || !armed || milliseconds - acceptedTime < 220) return false;
            int target = exactOctave ? expected[Position] : Music.Mod(expected[Position]);
            armed = false; lastAccepted = note; acceptedTime = milliseconds;
            if (note != target)
            {
                HadWrongNote = true;
                Feedback = "Heard " + Music.MidiName(reading.Midi) + "; expected " + (exactOctave ? Music.MidiName(expected[Position]) : Music.Chromatic[Music.Mod(expected[Position])]) + ". Retry this note.";
                return false;
            }
            Position++; stableMs = 0; candidate = -1;
            Feedback = Complete ? "Sequence verified from microphone. Pitch only, not fingering or technique." : "Matched " + Position + "/" + expected.Length + ". Play the next note.";
            return true;
        }
    }
}
