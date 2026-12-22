using System;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using GuitarCoach.Core;
using Windows.Devices.Enumeration;
using Windows.Media;
using Windows.Media.Audio;
using Windows.Media.Capture;
using Windows.Media.Devices;
using Windows.Media.MediaProperties;
using Windows.Media.Render;
using Windows.Foundation;

namespace GuitarCoach.Services
{
    public sealed class Microphone : IDisposable
    {
        [ComImport, Guid("5B0D3235-4DBA-4D44-865E-8F1D0E4FD04D"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private unsafe interface IMemoryBufferByteAccess
        {
            void GetBuffer(out byte* buffer, out uint capacity);
        }
        private AudioGraph graph;
        private AudioDeviceInputNode input;
        private AudioFrameOutputNode output;
        private readonly float[] window = new float[2048];
        private readonly object sync = new object();
        private int used, sinceAnalysis;
        private bool disposed;
        public event Action<PitchReading> Reading;
        public event Action<string> Failed;
        public async Task StartAsync()
        {
            if (disposed) throw new ObjectDisposedException("Microphone");
            if (graph != null) return;
            var devices = await DeviceInformation.FindAllAsync(MediaDevice.GetAudioCaptureSelector());
            if (disposed) return;
            if (devices.Count == 0) throw new InvalidOperationException("No microphone was found. Connect an input device; theory tools remain available.");
            using (var permission = new MediaCapture())
                await permission.InitializeAsync(new MediaCaptureInitializationSettings { StreamingCaptureMode = StreamingCaptureMode.Audio, MediaCategory = MediaCategory.Other });
            if (disposed) return;
            var encoding = AudioEncodingProperties.CreatePcm(16000, 1, 32);
            encoding.Subtype = MediaEncodingSubtypes.Float;
            var result = await AudioGraph.CreateAsync(new AudioGraphSettings(AudioRenderCategory.Media)
            {
                EncodingProperties = encoding,
                QuantumSizeSelectionMode = QuantumSizeSelectionMode.ClosestToDesired,
                DesiredSamplesPerQuantum = 512
            });
            if (result.Status != AudioGraphCreationStatus.Success) throw new InvalidOperationException("Audio graph unavailable: " + result.Status + ". Check Windows input devices.");
            if (disposed) { result.Graph.Dispose(); return; }
            graph = result.Graph;
            var capture = await graph.CreateDeviceInputNodeAsync(MediaCategory.Other, encoding);
            if (disposed) { if (capture.DeviceInputNode != null) capture.DeviceInputNode.Dispose(); return; }
            if (capture.Status != AudioDeviceNodeCreationStatus.Success)
            {
                Dispose();
                throw new InvalidOperationException("Microphone unavailable: " + capture.Status + ". Check microphone privacy permissions and device use.");
            }
            input = capture.DeviceInputNode;
            output = graph.CreateFrameOutputNode(encoding);
            input.AddOutgoingConnection(output);
            graph.QuantumStarted += QuantumStarted;
            graph.UnrecoverableErrorOccurred += UnrecoverableError;
            graph.Start();
        }
        private void UnrecoverableError(AudioGraph sender, AudioGraphUnrecoverableErrorOccurredEventArgs args)
        {
            var handler = Failed;
            if (handler != null) handler("Microphone stream failed: " + args.Error + ". Stop and reconnect the device.");
        }
        private unsafe void QuantumStarted(AudioGraph sender, object args)
        {
            lock (sync)
            {
            if (disposed) return;
            try
            {
                var node = output;
                if (node == null) return;
                using (var frame = node.GetFrame())
                using (var buffer = frame.LockBuffer(AudioBufferAccessMode.Read))
                using (var reference = buffer.CreateReference())
                {
                    byte* data; uint capacity;
                    ((IMemoryBufferByteAccess)reference).GetBuffer(out data, out capacity);
                    int count = (int)Math.Min(buffer.Length, capacity) / sizeof(float);
                    float* samples = (float*)data;
                    for (int i = 0; i < count; i++)
                    {
                        if (used == window.Length) { Array.Copy(window, 512, window, 0, window.Length - 512); used -= 512; }
                        window[used++] = samples[i]; sinceAnalysis++;
                    }
                    if (used == window.Length && sinceAnalysis >= 1024)
                    {
                        sinceAnalysis = 0;
                        var handler = Reading;
                        if (handler != null) handler(PitchDetector.Analyze(window, 16000));
                    }
                }
            }
            catch (Exception ex) when (ex is COMException || ex is ObjectDisposedException || ex is InvalidOperationException)
            {
                if (!disposed)
                {
                    var handler = Failed;
                    if (handler != null) handler("Microphone capture error: " + ex.Message);
                }
            }
            }
        }
        public void Dispose()
        {
            AudioGraph active;
            lock (sync)
            {
                if (disposed) return;
                disposed = true;
                active = graph; graph = null;
                if (active != null)
                {
                    active.QuantumStarted -= QuantumStarted;
                    active.UnrecoverableErrorOccurred -= UnrecoverableError;
                }
            }
            if (active != null)
            {
                active.Stop();
                active.Dispose();
            }
        }
    }
}
