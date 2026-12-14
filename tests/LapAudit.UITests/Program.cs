using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Input;
using System.Windows.Interop;
using System.Runtime.InteropServices;
using System.Windows.Threading;
using System.Windows.Media.Imaging;
using LapAudit.App;

namespace LapAudit.UITests;

// Opt-in Windows smoke test. Runs the real read-only providers and skips every manual check.
internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        if (args.Length != 1) return 2;
        string root = Directory.CreateDirectory(Path.Combine(args[0], Guid.NewGuid().ToString("N"))).FullName;
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        app.Startup += async (_, _) =>
        {
            try
            {
                var w = new MainWindow();
                var initial = w.Start();
                for (int i = 0; i < 600 && !w.Message.Text.Contains("1 / 12") && !initial.IsCompleted; i++)
                    await Task.Delay(25);
                if (initial.IsCompleted) throw new Exception("No active scan for cancellation test");
                Click(w.Actions, 0);
                for (int i = 0; i < 600 && !w.Message.Text.Contains("2 / 12") && !initial.IsCompleted; i++)
                    await Task.Delay(25);
                Click(w.Actions, 1);
                await initial;
                if (!w.Message.Text.Contains("หยุดสแกน")) throw new Exception("Stop failed");
                await w.Start();
                Click(w.Nav, 1);
                await CheckKeyboardFocus(w);
                Click(w.Nav, 1);
                var notes = w.Page.Children.OfType<TextBox>().Single();
                notes.Text = "UI test · skipped";
                Click(w.Nav, 0);
                Click(w.Nav, 1);
                if (w.Page.Children.OfType<TextBox>().Single().Text != notes.Text) throw new Exception("Lost notes");
                for (int i = 0; i < 12; i++)
                {
                    var picker = w.Page.Children.OfType<ComboBox>().First();
                    if (picker.SelectedIndex != (i < 8 ? i : i-8)) throw new Exception("Wrong step");
                    if (i == 1) Render(w, Path.Combine(root,"keyboard.png"));
                    Click(w.Actions, 2);
                }
                Render(w, Path.Combine(root,"review.png"));
                var retry = w.Page.Children.OfType<Expander>().First(x =>
                    ((TextBlock)x.Header).Text.Contains("หน้าจอ"));
                var retryButton = ((StackPanel)retry.Content).Children.OfType<Button>().Single();
                retryButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                w.Page.Children.OfType<TextBox>().Single().Text = "UI test · revised";
                Click(w.Actions, 2);
                Click(w.Nav, 4);
                for (int i = 0; i < 4; i++) Click(w.Actions, 2);
                var reviewFields = w.Page.Children.OfType<TextBox>().ToList();
                reviewFields.Last().Text = "Roundtrip <note>";
                w.FinalizeSession();
                await w.WriteReport(Path.Combine(root, "missing"));
                if (!w.NewButton.IsEnabled) throw new Exception("Retry disabled");
                await w.WriteReport(root);
                var file = Directory.GetFiles(root, "report.json", SearchOption.AllDirectories).Single();
                using var json = JsonDocument.Parse(File.ReadAllText(file));
                var results = json.RootElement.GetProperty("results").EnumerateArray().ToList();
                if (results.Count != 29 || results.Count(x => x.GetProperty("status").GetString() == "NOT_TESTED") < 16
                    || !File.Exists(Path.ChangeExtension(file,"html"))) throw new Exception("Incomplete export");
                var html = File.ReadAllText(Path.ChangeExtension(file,"html"));
                var text = System.Net.WebUtility.HtmlDecode(html);
                var revised = results.Single(r => r.GetProperty("testId").GetString() == "DISPLAY_PATTERN");
                if (revised.GetProperty("notes").GetString() != "UI test · revised"
                    || !html.Contains("Roundtrip &lt;note&gt;") || !text.Contains("UI test · revised") || text.Contains("UI test · skipped")
                    || !json.RootElement.GetProperty("verdict").GetString()!.Equals("INCOMPLETE")
                        && !json.RootElement.GetProperty("verdict").GetString()!.Equals("FAILED"))
                    throw new Exception("Review data or verdict mismatch");
                await w.Start();
                Click(w.Nav, 3);
                if (w.Page.Children.OfType<TextBox>().Any(t => t.Text.Length > 0))
                    throw new Exception("Prior session field retained");
                w.FinalizeSession();
                await w.WriteReport(root);
                if (Directory.GetFiles(root, "report.json", SearchOption.AllDirectories).Length != 2
                    || File.ReadAllText(Path.ChangeExtension(file,"html")) != html)
                    throw new Exception("Prior report changed");
                Console.WriteLine($"29 results, all manual checks skipped, retry and both exports OK. {root}");
                app.Shutdown(0);
            }
            catch (Exception ex) { Console.Error.WriteLine(ex); app.Shutdown(1); }
        };
        return app.Run();
    }

    [DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr hwnd, int message, IntPtr key, IntPtr flags);

    // Exercise native messages only on our own WPF test surface. Never send global input.
    private static async Task CheckKeyboardFocus(MainWindow w)
    {
        var content = w.Content;
        w.Content = null;
        var host = new Window { Width = 1050, Height = 680, ShowInTaskbar = false,
            WindowStartupLocation = WindowStartupLocation.Manual, Left = -32000, Top = -32000,
            Content = content };
        try
        {
            host.Show();
            var hwnd = new WindowInteropHelper(host).Handle;
            var picker = w.Page.Children.OfType<ComboBox>().Single();
            picker.Focus();
            picker.SelectedIndex = 1;
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            var panel = (StackPanel)w.Page.Children.OfType<Border>().Single().Child;
            if (!panel.IsKeyboardFocused) throw new Exception("Keyboard panel did not take focus from picker");
            var key = panel.Children.OfType<WrapPanel>().SelectMany(row => row.Children.OfType<TextBlock>())
                .Single(label => label.Text == "A");
            void Send(int vk, bool down)
            {
                SendMessage(hwnd, down ? 0x100 : 0x101, vk, down ? 1 : unchecked((int)0xC0000001));
            }
            Send(65, true);
            if (key.Background != Brushes.PeachPuff) throw new Exception("Key down not shown");
            Send(65, false);
            if (key.Background != Brushes.LightGreen) throw new Exception("Key up not shown");
            Send(9, true);
            Send(9, false);
            if (!panel.IsKeyboardFocused) throw new Exception("Tab left keyboard test");
            Send(27, true);
            Send(27, false);
            if (panel.IsKeyboardFocused) throw new Exception("Esc failed to stop keyboard test");
            var note = w.Page.Children.OfType<TextBox>().Single();
            note.Focus();
            Send(65, true);
            if (key.Background != Brushes.LightGreen) throw new Exception("Captured key from notes");
            Send(65, false);
            var resume = w.Page.Children.OfType<WrapPanel>().Single().Children.OfType<Button>().Single();
            resume.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            if (!panel.IsKeyboardFocused) throw new Exception("Resume failed");
            Send(65, true);
            if (key.Background != Brushes.PeachPuff) throw new Exception("Key not received on resume");
            Send(65, false);
            Click(w.Actions, 2);
            if (panel.IsKeyboardFocused) throw new Exception("Detached panel still focused");
            Click(w.Nav, 1);
            Click(w.Actions, 2);
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            var nextPanel = (StackPanel)w.Page.Children.OfType<Border>().Single().Child;
            if (!nextPanel.IsKeyboardFocused) throw new Exception("No keyboard focus after display step");
            Console.WriteLine("Keyboard picker, display step, key down/up, Tab, Esc, resume and notes isolation OK");
        }
        finally
        {
            host.Content = null;
            host.Close();
            w.Content = content;
        }
    }

    private static void Click(Panel panel, int index)
    {
        var button = (Button)panel.Children[index];
        if (!button.IsEnabled) throw new Exception("Disabled: " + button.Content);
        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    }

    private static void Render(Window window, string file)
    {
        var view = (FrameworkElement)window.Content;
        var size = new Size(1050, 680);
        view.Measure(size);
        view.Arrange(new Rect(size));
        view.UpdateLayout();
        var image = new RenderTargetBitmap(1050,680,96,96,PixelFormats.Pbgra32);
        image.Render(view);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(image));
        using var stream = File.Create(file);
        encoder.Save(stream);
    }
}
