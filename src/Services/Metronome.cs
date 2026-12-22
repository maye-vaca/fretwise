using System;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using GuitarCoach.Core;
using Windows.Media;
using Windows.Media.Audio;
using Windows.Media.MediaProperties;
using Windows.Media.Render;

namespace GuitarCoach.Services
{
    public sealed class Metronome : IDisposable
    {
        [ComImport, Guid("5B0D3235-4DBA-4D44-865E-8F1D0E4FD04D"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private unsafe interface IMemoryBufferByteAccess { void GetBuffer(out byte* buffer, out uint capacity); }
        private readonly object sync = new object();
        private readonly MetronomeClock clock = new MetronomeClock();
        private AudioGraph graph;
        private AudioFrameInputNode input;
        private bool disposed, failed;
        private float[] samples = new float[0];
        public event Action<string> Failed;
        public long Beats { get { lock (sync) return clock.Beats; } }
        public void SetTempo(int tempo) { lock (sync) clock.SetTempo(tempo); }
        public async Task StartAsync()
        {
            if (disposed) throw new ObjectDisposedException(nameof(Metronome));
            var encoding = AudioEncodingProperties.CreatePcm(MetronomeClock.SampleRate, 1, 32);
            encoding.Subtype = MediaEncodingSubtypes.Float;
            var created = await AudioGraph.CreateAsync(new AudioGraphSettings(AudioRenderCategory.Media)
            {
                EncodingProperties = encoding, QuantumSizeSelectionMode = QuantumSizeSelectionMode.ClosestToDesired,
                DesiredSamplesPerQuantum = 480
            });
            if (created.Status != AudioGraphCreationStatus.Success)
                throw new InvalidOperationException("Click audio unavailable: " + created.Status + ". Try Visual only.");
            if (disposed) { created.Graph.Dispose(); return; }
            graph = created.Graph;
            var output = await graph.CreateDeviceOutputNodeAsync();
            if (disposed) { if (output.DeviceOutputNode != null) output.DeviceOutputNode.Dispose(); return; }
            if (output.Status != AudioDeviceNodeCreationStatus.Success)
                throw new InvalidOperationException("Speaker output unavailable: " + output.Status + ". Try Visual only.");
            input = graph.CreateFrameInputNode(encoding);
            input.AddOutgoingConnection(output.DeviceOutputNode);
            input.QuantumStarted += SupplySamples;
            graph.UnrecoverableErrorOccurred += AudioFailed;
            lock (sync) clock.Start();
            graph.Start();
        }
        private void AudioFailed(AudioGraph sender, AudioGraphUnrecoverableErrorOccurredEventArgs args)
        {
            ReportFailure("Metronome audio failed: " + args.Error + ". Playback stopped. Try Visual only.");
        }
        private void ReportFailure(string message)
        {
            lock (sync)
            {
                if (disposed || failed) return;
                failed = true; clock.Stop();
            }
            var handler = Failed;
            if (handler != null) handler(message);
        }
        private unsafe void SupplySamples(AudioFrameInputNode sender, FrameInputNodeQuantumStartedEventArgs args)
        {
            lock (sync)
            {
                if (disposed || failed || args.RequiredSamples == 0) return;
                try
                {
                    int count = checked((int)args.RequiredSamples);
                    if (samples.Length != count) samples = new float[count];
                    clock.Render(samples);
                    using (var frame = new AudioFrame(checked((uint)(count * sizeof(float)))))
                    {
                        using (var buffer = frame.LockBuffer(AudioBufferAccessMode.Write))
                        using (var reference = buffer.CreateReference())
                        {
                            byte* data; uint capacity;
                            ((IMemoryBufferByteAccess)reference).GetBuffer(out data, out capacity);
                            if (capacity < count * sizeof(float)) throw new InvalidOperationException("Audio buffer is too small.");
                            for (int i = 0; i < count; i++) ((float*)data)[i] = samples[i];
                        }
                        sender.AddFrame(frame);
                    }
                }
                catch (Exception ex) when (ex is COMException || ex is ObjectDisposedException || ex is InvalidOperationException || ex is OverflowException)
                {
                    ReportFailure("Metronome audio error: " + ex.Message + ". Playback stopped.");
                }
            }
        }
        public void Dispose()
        {
            AudioGraph active;
            lock (sync)
            {
                if (disposed) return;
                disposed = true; clock.Stop();
                active = graph; graph = null;
                if (input != null) input.QuantumStarted -= SupplySamples;
                if (active != null) active.UnrecoverableErrorOccurred -= AudioFailed;
            }
            if (active != null)
            {
                try { active.Stop(); }
                finally { active.Dispose(); }
            }
        }
    }
}
