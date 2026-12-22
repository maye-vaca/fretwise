using System;
using System.Globalization;

namespace GuitarCoach.Core
{
    public sealed class MetronomeClock
    {
        public const int DefaultTempo = 80, MinimumTempo = 30, MaximumTempo = 240, SampleRate = 48000;
        private double nextBeat;
        private long position;
        private int clickSample = 1000;
        private uint noise = 17;
        public int Tempo { get; private set; } = DefaultTempo;
        public bool Running { get; private set; }
        public long Beats { get; private set; }
        public static bool TryTempo(string text, out int tempo)
        {
            return int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out tempo) &&
                tempo >= MinimumTempo && tempo <= MaximumTempo;
        }
        public void SetTempo(int tempo)
        {
            if (tempo < MinimumTempo || tempo > MaximumTempo) throw new ArgumentOutOfRangeException(nameof(tempo));
            if (tempo == Tempo) return;
            Tempo = tempo;
            if (Running) nextBeat = position + Interval;
        }
        private double Interval { get { return SampleRate * 60.0 / Tempo; } }
        public void Start()
        {
            position = 0; nextBeat = 0; Beats = 0; clickSample = 1000; noise = 17; Running = true;
        }
        public void Stop() { Running = false; clickSample = 1000; }
        public void Advance(long samples)
        {
            if (samples < 0) throw new ArgumentOutOfRangeException(nameof(samples));
            if (!Running || samples == 0) return;
            long end = position + samples;
            if (nextBeat < end)
            {
                long count = (long)Math.Ceiling((end - nextBeat) / Interval);
                Beats += count; nextBeat += count * Interval;
            }
            position = end;
        }
        public void Render(float[] samples)
        {
            for (int i = 0; i < samples.Length; i++)
            {
                if (!Running) { samples[i] = 0; continue; }
                if (position >= nextBeat)
                {
                    Beats++; nextBeat += Interval; clickSample = 0;
                }
                // Microphone safety never relies on this short tick being non-pitched.
                if (clickSample < 384)
                {
                    noise ^= noise << 13; noise ^= noise >> 17; noise ^= noise << 5;
                    double envelope = 1 - clickSample / 384.0;
                    samples[i] = (float)(((noise & 65535) / 32767.5 - 1) * envelope * envelope * .25);
                    clickSample++;
                }
                else samples[i] = 0;
                position++;
            }
        }
    }

    public sealed class MetronomeSession
    {
        public int Tempo { get; private set; } = MetronomeClock.DefaultTempo;
        public bool Audible { get; private set; } = true;
        public bool Running { get; private set; }
        public bool Starting { get; private set; }
        public string Error { get; private set; }
        public bool SetTempo(string text)
        {
            int tempo;
            if (!MetronomeClock.TryTempo(text, out tempo))
            {
                Error = "Enter a whole-number tempo from 30 to 240 BPM.";
                Stop(); return false;
            }
            Tempo = tempo; Error = null; return true;
        }
        public void SetAudible(bool audible) { Stop(); Audible = audible; Error = null; }
        public bool Begin(bool microphoneActive)
        {
            if (Running || Starting) return false;
            if (Audible && microphoneActive)
            {
                Error = "Stop the microphone before starting an audible click, or select Visual only.";
                return false;
            }
            Error = null; Starting = true; return true;
        }
        public void Ready() { if (Starting) { Starting = false; Running = true; } }
        public bool MicrophoneStarting()
        {
            bool stopped = Audible && (Starting || Running);
            if (stopped) Stop();
            return stopped;
        }
        public void Fail(string message) { Stop(); Error = message; }
        public void Stop() { Starting = false; Running = false; }
    }

    public sealed class MicrophoneQuietGate
    {
        private double? quietSince;
        public bool Armed { get; private set; }
        public void Arm() { Armed = true; quietSince = null; }
        public bool Observe(PitchReading reading, double milliseconds)
        {
            if (!Armed) return true;
            if (reading.Level >= .006 || reading.Reliable) { quietSince = null; return false; }
            if (!quietSince.HasValue) quietSince = milliseconds;
            if (milliseconds - quietSince.Value < 300) return false;
            Armed = false; quietSince = null; return true;
        }
    }
}
