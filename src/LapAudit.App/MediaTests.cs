using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using NAudio.Wave;
using global::Windows.Graphics.Imaging;
using global::Windows.Media.Capture;
using global::Windows.Media.Capture.Frames;
using global::Windows.Media.MediaProperties;
using global::Windows.Storage.Streams;

namespace LapAudit.App;

public partial class MainWindow
{
    private static WaveOutEvent Play(byte[] data, WaveFormat format)
    {
        var player = new WaveOutEvent();
        try
        {
            var buffer = new BufferedWaveProvider(format) { ReadFully = false, BufferLength = data.Length + format.BlockAlign };
            buffer.AddSamples(data, 0, data.Length);
            player.Init(buffer);
            player.Play();
            return player;
        }
        catch { player.Dispose(); throw; }
    }

    private void SpeakerPanel()
    {
        var volume = new Slider { Minimum = 0, Maximum = 0.45, Value = 0.08, Margin = new Thickness(5,14,5,12) };
        Page.Children.Add(volume);
        var panel = new WrapPanel();
        var state = Label("ระดับเสียงทดสอบ • ไม่เปลี่ยนระดับเสียงระบบ");
        WaveOutEvent? output = null;
        void Tone(int side)
        {
            try
            {
                output?.Dispose();
                const int samples = 22050;
                var data = new byte[samples * 4];
                for (int i = 0; i < samples; i++)
                {
                    double fade = Math.Min(1, Math.Min(i, samples-i) / 500.0);
                    short value = (short)(volume.Value * fade * short.MaxValue * Math.Sin(2 * Math.PI * 440 * i / 44100));
                    BitConverter.TryWriteBytes(data.AsSpan(i * 4 + side * 2), value);
                }
                output = Play(data, new WaveFormat(44100, 16, 2));
                state.Text = side == 0 ? "ทดสอบด้านซ้าย" : "ทดสอบด้านขวา";
            }
            catch (Exception ex) { state.Text = ex.Message; }
        }
        panel.Children.Add(Btn("◀   ซ้าย", () => Tone(0)));
        panel.Children.Add(Btn("ขวา   ▶", () => Tone(1)));
        Page.Children.Add(panel);
        Page.Children.Add(state);
        leave = () => output?.Dispose();
    }

    private void MicrophonePanel()
    {
        var devices = new ComboBox { Padding = new Thickness(6) };
        var meter = new ProgressBar { Height = 12, Maximum = 32768, Margin = new Thickness(0,10,0,10) };
        var state = Label("พร้อมทดสอบ");
        var format = new WaveFormat(16000, 16, 1);
        var data = new byte[format.AverageBytesPerSecond * 4];
        int count = 0;
        WaveInEvent? input = null;
        WaveOutEvent? output = null;
        void Stop()
        {
            var old = input;
            input = null;
            old?.Dispose();
            output?.Dispose();
            output = null;
            devices.IsEnabled = true;
            meter.Value = 0;
        }
        void Begin()
        {
            Stop();
            try
            {
                if (devices.SelectedIndex < 0) { state.Text = "ไม่พบไมค์"; return; }
                count = 0;
                var capture = new WaveInEvent { DeviceNumber = devices.SelectedIndex, WaveFormat = format };
                input = capture;
                capture.DataAvailable += (_, e) =>
                {
                    var chunk = e.Buffer.AsSpan(0, e.BytesRecorded).ToArray();
                    Dispatcher.InvokeAsync(() =>
                    {
                        if (capture != input) return;
                        var length = Math.Min(chunk.Length, data.Length - count);
                        Array.Copy(chunk, 0, data, count, length);
                        count += length;
                        int peak = 0;
                        for (int i = 0; i + 1 < length; i += 2)
                            peak = Math.Max(peak, Math.Abs((int)BitConverter.ToInt16(chunk, i)));
                        meter.Value = peak;
                        if (count == data.Length) { Stop(); state.Text = "ครบ 4 วินาที • กดฟังกลับ"; }
                    });
                };
                capture.RecordingStopped += (_, e) => Dispatcher.InvokeAsync(() =>
                {
                    if (capture != input) return;
                    Stop();
                    state.Text = e.Exception?.Message ?? "หยุดรับเสียง";
                });
                capture.StartRecording();
                devices.IsEnabled = false;
                state.Text = "กำลังรับเสียง • สูงสุด 4 วินาที";
            }
            catch (Exception ex) { Stop(); state.Text = "ตรวจสิทธิ์ไมค์ • " + ex.Message; }
        }
        try
        {
            for (int i = 0; i < WaveInEvent.DeviceCount; i++) devices.Items.Add(WaveInEvent.GetCapabilities(i).ProductName);
            if (devices.Items.Count > 0) devices.SelectedIndex = 0;
            else state.Text = "ไม่พบอุปกรณ์รับเสียง";
        }
        catch (Exception ex) { state.Text = ex.Message; }
        Page.Children.Add(devices);
        Page.Children.Add(meter);
        var buttons = new WrapPanel();
        buttons.Children.Add(Btn("เริ่มรับเสียง", Begin));
        buttons.Children.Add(Btn("หยุด", () => { Stop(); state.Text = "หยุดแล้ว"; }));
        buttons.Children.Add(Btn("ฟังกลับ", () =>
        {
            Stop();
            try { if (count > 0) output = Play(data[..count], format); }
            catch (Exception ex) { state.Text = ex.Message; }
        }));
        Page.Children.Add(buttons);
        Page.Children.Add(state);
        leave = () => { Stop(); Array.Clear(data); };
    }

    private void CameraPanel()
    {
        var image = new Image { Height = 195, Stretch = Stretch.Uniform };
        var state = Label("กล้องปิดอยู่");
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(85) };
        MediaCapture? camera = null;
        MediaFrameReader? reader = null;
        void Stop()
        {
            timer.Stop();
            image.Source = null;
            reader?.Dispose();
            camera?.Dispose();
            reader = null;
            camera = null;
            state.Text = "กล้องปิดอยู่";
        }
        timer.Tick += (_, _) =>
        {
            try
            {
                using var frame = reader?.TryAcquireLatestFrame();
                using var raw = frame?.VideoMediaFrame?.SoftwareBitmap;
                if (raw == null) return;
                using var bitmap = SoftwareBitmap.Convert(raw, BitmapPixelFormat.Bgra8, BitmapAlphaMode.Ignore);
                int stride = bitmap.PixelWidth * 4;
                var pixels = new byte[stride * bitmap.PixelHeight];
                var buffer = new global::Windows.Storage.Streams.Buffer((uint)pixels.Length);
                bitmap.CopyToBuffer(buffer);
                using var stream = DataReader.FromBuffer(buffer);
                stream.ReadBytes(pixels);
                image.Source = BitmapSource.Create(bitmap.PixelWidth, bitmap.PixelHeight, 96, 96,
                    PixelFormats.Bgr32, null, pixels, stride);
                state.Text = "ภาพสด • ไม่บันทึกภาพ";
            }
            catch (Exception ex) { Stop(); state.Text = ex.Message; }
        };
        async void Open()
        {
            if (camera != null) return;
            MediaCapture? capture = null;
            try
            {
                capture = new MediaCapture();
                camera = capture;
                state.Text = "กำลังเปิดกล้อง";
                await capture.InitializeAsync(new MediaCaptureInitializationSettings
                {
                    StreamingCaptureMode = StreamingCaptureMode.Video,
                    MemoryPreference = MediaCaptureMemoryPreference.Cpu
                });
                if (camera != capture) return;
                var source = capture.FrameSources.Values.FirstOrDefault(s => s.Info.SourceKind == MediaFrameSourceKind.Color);
                if (source == null) throw new InvalidOperationException("ไม่พบกล้องสี");
                var created = await capture.CreateFrameReaderAsync(source, MediaEncodingSubtypes.Bgra8);
                if (camera != capture) { created.Dispose(); return; }
                reader = created;
                var status = await created.StartAsync();
                if (camera != capture) return;
                if (status != MediaFrameReaderStartStatus.Success) throw new InvalidOperationException(status.ToString());
                timer.Start();
            }
            catch (Exception ex)
            {
                if (camera != capture) return;
                Stop();
                state.Text = "เปิดกล้องไม่ได้ ตรวจสิทธิ์และอุปกรณ์ • " + ex.Message;
            }
        }
        var panel = new WrapPanel();
        panel.Children.Add(Btn("เปิดภาพสด", Open));
        panel.Children.Add(Btn("ปิดกล้อง", Stop));
        Page.Children.Add(panel);
        Page.Children.Add(image);
        Page.Children.Add(state);
        leave = Stop;
    }
}
