using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using LapAudit.Contracts;
using LapAudit.Windows.Native;
using global::Windows.Devices.Enumeration;

namespace LapAudit.App;

public partial class MainWindow
{
    private sealed record Check(string Id, string Requirement, string Title, string Instruction);
    private static readonly Check[] checks =
    [
        new(TestIds.DisplayPattern,"FR-030","หน้าจอ","มองหาจุดเสีย สีผิดเพี้ยน แสงรั่ว และการกะพริบ คลิกหรือกด Space เพื่อเปลี่ยนสี กด Esc เพื่อออก"),
        new(TestIds.Keyboard,"FR-031","คีย์บอร์ด","กดปุ่มทีละปุ่ม สีส้มคือกำลังกด สีเขียวคือปล่อยแล้ว กด Esc เพื่อพัก ปุ่ม Fn บางรุ่นอาจไม่ส่งสัญญาณ"),
        new(TestIds.Touchpad,"FR-032","ทัชแพด","เลื่อนตัวชี้ คลิกซ้าย ขวา เลื่อนสองนิ้ว และลองซูมในพื้นที่ทดสอบ"),
        new(TestIds.Speaker,"FR-033","ลำโพง","เริ่มที่ระดับเสียงเบา ทดสอบทีละข้างและฟังว่าเสียงออกถูกด้านโดยไม่แตก"),
        new(TestIds.Microphone,"FR-034","ไมโครโฟน","เลือกไมค์ กดเริ่มแล้วพูดสั้น ๆ ดูระดับเสียงและฟังกลับ ตัวอย่างเสียงอยู่ในหน่วยความจำเท่านั้น"),
        new(TestIds.Webcam,"FR-035","กล้อง","ตรวจฝาปิดกล้องและสิทธิ์ก่อนเปิดภาพสด ยืนยันว่าภาพชัดและไม่ค้าง"),
        new(TestIds.UsbPort,"FR-036","พอร์ต USB","ห้ามถอด USB ที่รันโปรแกรม ใช้อุปกรณ์ข้อมูลตัวที่สองทีละช่อง ระบุตำแหน่งและผลแต่ละพอร์ตในหมายเหตุ การตรวจพบข้อมูลไม่ยืนยันการชาร์จหรือส่งภาพ"),
        new(TestIds.Charger,"FR-037","ไฟและการชาร์จ","ตรวจสายก่อน เชื่อมต่อและถอดอะแดปเตอร์เมื่อปลอดภัย สังเกตสถานะไฟและการชาร์จแยกกัน แบตเตอรี่เต็มอาจไม่ชาร์จเพิ่ม"),
        new(TestIds.PhysicalChassis,"FR-050","ฝาและฐาน","ตรวจรอยบุบ รอยแตก รอยขีดข่วน และการโก่งตัวของฝาและฐาน"),
        new(TestIds.PhysicalHingeDisplay,"FR-051","บานพับและจอ","ตรวจกรอบจอและบานพับ ลองกางพับอย่างเบามือ หยุดหากติดขัด"),
        new(TestIds.PhysicalInputsPorts,"FR-052","ปุ่มและพอร์ต","ตรวจปุ่ม ทัชแพด ฝาปิด พอร์ต และน็อตที่หายหรือหลวม"),
        new(TestIds.PhysicalAdapterBattery,"FR-053","อะแดปเตอร์และแบตเตอรี่","ตรวจสายไฟและสภาพภายนอกโดยไม่แกะเครื่อง ฟังเสียงพัดลม หยุดหากพบความเสียหาย"),
        new(TestIds.ExternalDisplay,"FR-038","จอภายนอก","เสียบจอที่รองรับ กดอ่านอุปกรณ์แล้วตรวจภาพบนจอจริง"),
        new(TestIds.AudioJack,"FR-039","ช่องหูฟัง","เสียบหูฟัง ปรับเสียงเบา แล้วฟังเสียงทดสอบซ้ายขวาผ่านอุปกรณ์เสียงเริ่มต้น"),
        new(TestIds.BluetoothWifi,"FR-040","Bluetooth และ Wi-Fi","เชื่อมต่ออุปกรณ์หรือเครือข่ายทดสอบที่ได้รับอนุญาตผ่าน Windows แล้วตรวจสถานะ"),
        new(TestIds.EthernetSdReader,"FR-041","Ethernet และ SD","เชื่อมต่อสายหรือสื่อทดสอบที่รองรับ ตรวจสถานะและระบุชนิดที่ทดสอบในหมายเหตุ")
    ];

    private void Record(Check item, ResultStatus status, string notes) =>
        session.Record(new InspectionResult
        {
            TestId = item.Id, Title = item.Title, RequirementId = item.Requirement,
            Mode = ResultMode.Manual, Status = status, Source = "Operator",
            Notes = notes.Trim(), RuleVersion = rules.Version,
            ReasonCode = status is ResultStatus.NotSupported or ResultStatus.Inconclusive ? "OPERATOR_REPORTED" : null
        });

    private void Guided()
    {
        var item = checks[current];
        if (session.GetResult(item.Id) == null) Record(item, ResultStatus.NotTested, "");
        var previous = session.GetResult(item.Id)!;
        var first = page switch { 1 => 0, 2 => 8, _ => 12 };
        var last = page switch { 1 => 8, 2 => 12, _ => checks.Length };
        Message.Text = "หากพบแบตเตอรี่บวมหรือสายชำรุด ให้หยุดการทดสอบที่เกี่ยวข้องทันที";
        var picker = new ComboBox { Padding = new Thickness(8), Margin = new Thickness(0,0,0,10) };
        for (int i = first; i < last; i++)
            picker.Items.Add($"{i-first+1:00}   {checks[i].Title}   ·   {session.GetResult(checks[i].Id)?.Status ?? ResultStatus.NotTested}");
        picker.SelectedIndex = current - first;
        picker.SelectionChanged += (_, _) =>
        {
            if (picker.SelectedIndex < 0) return;
            current = first + picker.SelectedIndex;
            ShowPage(page);
        };
        Page.Children.Add(picker);
        Heading(item.Title);
        Page.Children.Add(Label(item.Instruction));
        switch (item.Id)
        {
            case TestIds.DisplayPattern: Page.Children.Add(Btn("เปิดสีเต็มจอ", Patterns)); break;
            case TestIds.Keyboard: KeyboardPanel(); break;
            case TestIds.Touchpad: TouchPanel(); break;
            case TestIds.ExternalDisplay:
            case TestIds.BluetoothWifi:
            case TestIds.EthernetSdReader: ExtraPanel(item.Id); break;
            case TestIds.AudioJack:
            case TestIds.Speaker: SpeakerPanel(); break;
            case TestIds.Microphone: MicrophonePanel(); break;
            case TestIds.Webcam: CameraPanel(); break;
            case TestIds.UsbPort: UsbPanel(); break;
            case TestIds.Charger: ChargerPanel(); break;
        }
        var notes = new TextBox { Text = previous.Notes ?? "", TextWrapping = TextWrapping.Wrap, MaxLength = 1500 };
        Page.Children.Add(Label("หมายเหตุ • บันทึกตำหนิหรือเหตุผลที่ข้าม", 14));
        Page.Children.Add(notes);
        notes.TextChanged += (_, _) => session.Record(previous with { Notes = notes.Text.Trim() });
        void Choose(ResultStatus status)
        {
            Record(item, status, notes.Text);
            if (status == ResultStatus.NotTested)
                session.Record(session.GetResult(item.Id)! with { ReasonCode = "SKIPPED" });
            current++;
            ShowPage(current < last ? page : page == 1 ? 2 : 3);
        }
        Actions.Children.Add(Btn("ผ่าน", () => Choose(ResultStatus.Pass), true));
        Actions.Children.Add(Btn("ไม่ผ่าน", () => Choose(ResultStatus.Fail)));
        Actions.Children.Add(Btn("ข้าม", () => Choose(ResultStatus.NotTested)));
        Actions.Children.Add(Btn("ไม่รองรับ", () => Choose(ResultStatus.NotSupported)));
        Actions.Children.Add(Btn("สรุปไม่ได้", () => Choose(ResultStatus.Inconclusive)));
    }

    private void ExtraPanel(string id)
    {
        var info = Label("");
        Page.Children.Add(Btn("อ่านอุปกรณ์", async () =>
        {
            info.Text = "กำลังตรวจอุปกรณ์…";
            try
            {
                var query = id switch
                {
                    TestIds.ExternalDisplay => "SELECT Name, Status FROM Win32_PnPEntity WHERE PNPClass = 'Monitor'",
                    TestIds.BluetoothWifi => "SELECT Name, Status FROM Win32_PnPEntity WHERE PNPClass = 'Bluetooth' OR PNPClass = 'Net'",
                    _ => "SELECT Name, Status FROM Win32_PnPEntity WHERE PNPClass = 'DiskDrive' OR PNPClass = 'Net'"
                };
                var names = await Task.Run(() => LapAudit.Windows.Wmi.WmiQuery.Select(query)
                    .Select(d => $"{d["Name"]} · {d["Status"]}").Take(30).ToList());
                if (id != TestIds.ExternalDisplay)
                    names.AddRange(System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces()
                        .Where(n => n.NetworkInterfaceType is System.Net.NetworkInformation.NetworkInterfaceType.Ethernet
                            or System.Net.NetworkInformation.NetworkInterfaceType.Wireless80211)
                        .Select(n => $"{n.Name} · {n.OperationalStatus}"));
                info.Text = names.Count == 0 ? "ไม่มีข้อมูล" : string.Join(Environment.NewLine, names);
            }
            catch (Exception ex) { info.Text = ex.Message; }
        }));
        Page.Children.Add(info);
        if (id == TestIds.BluetoothWifi) NetworkCheck();
    }

    private void Patterns()
    {
        Brush[] colors = [Brushes.Black, Brushes.White, Brushes.Red, Brushes.Green, Brushes.Blue];
        int i = 0;
        var screen = new Window { Owner = this, WindowStyle = WindowStyle.None, WindowState = WindowState.Maximized,
            ResizeMode = ResizeMode.NoResize, Background = colors[0], ShowInTaskbar = false };
        void Next() { if (++i < colors.Length) screen.Background = colors[i]; else screen.Close(); }
        screen.MouseDown += (_, _) => Next();
        screen.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape) screen.Close();
            else if (e.Key == Key.Space && !e.IsRepeat) Next();
        };
        screen.ShowDialog();
    }

    private void KeyboardPanel()
    {
        var panel = new StackPanel { Focusable = true, Background = Ink("#EBF2F5") };
        InputMethod.SetIsInputMethodEnabled(panel, false);
        var state = Label("คลิกแผงหรือกดเริ่มรับปุ่ม", 14);
        var resume = Btn("เริ่มรับปุ่ม", () => panel.Focus(), true);
        var outline = new Border
        {
            Child = panel, Padding = new Thickness(3), BorderThickness = new Thickness(2),
            CornerRadius = new CornerRadius(5), BorderBrush = Ink("#C8D6DE")
        };
        var keys = new Dictionary<Key, TextBlock>();
        string[] rows = ["Escape F1 F2 F3 F4 F5 F6 F7 F8 F9 F10 F11 F12 Delete",
            "Oem3 D1 D2 D3 D4 D5 D6 D7 D8 D9 D0 OemMinus OemPlus Back",
            "Tab Q W E R T Y U I O P Oem4 Oem6 Oem5","CapsLock A S D F G H J K L Oem1 Oem7 Return",
            "LeftShift Z X C V B N M OemComma OemPeriod Oem2 RightShift",
            "LeftCtrl LWin LeftAlt Space RightAlt RightCtrl Left Up Down Right"];
        var extra = new WrapPanel();
        TextBlock Add(Key key, WrapPanel row)
        {
            var caption = key switch
            {
                >= Key.D0 and <= Key.D9 => ((int)key - (int)Key.D0).ToString(),
                Key.Oem3 => "~", Key.OemMinus => "-", Key.OemPlus => "=", Key.Oem4 => "[",
                Key.Oem6 => "]", Key.Oem5 => "\\", Key.Oem1 => ";", Key.Oem7 => "'",
                Key.OemComma => ",", Key.OemPeriod => ".", Key.Oem2 => "/", Key.Back => "Backspace",
                Key.CapsLock => "Caps", Key.Return => "Enter", Key.Escape => "Esc",
                Key.Left => "←", Key.Up => "↑", Key.Down => "↓", Key.Right => "→", _ => key.ToString()
            };
            var box = Label(caption, 12);
            box.MinWidth = key == Key.Space ? 134 : 31;
            box.TextAlignment = TextAlignment.Center;
            box.Padding = new Thickness(5);
            box.Margin = new Thickness(2);
            box.Background = Brushes.White;
            row.Children.Add(box);
            return keys[key] = box;
        }
        foreach (var line in rows)
        {
            var row = new WrapPanel();
            foreach (var key in line.Split(' ')) Add(Enum.Parse<Key>(key), row);
            panel.Children.Add(row);
        }
        panel.Children.Add(extra);
        // ComboBox and ScrollViewer can reclaim focus during selection and mouse bubbling.
        panel.Loaded += (_, _) => Dispatcher.InvokeAsync(() =>
        {
            if (!panel.IsLoaded || !panel.IsVisible || !Page.Children.Contains(outline)) return;
            if (Keyboard.FocusedElement is TextBox || panel.IsKeyboardFocused) return;
            panel.Focus();
        }, DispatcherPriority.ContextIdle);
        outline.PreviewMouseLeftButtonDown += (_, e) =>
        {
            panel.Focus();
            e.Handled = true;
        };
        panel.GotKeyboardFocus += (_, _) =>
        {
            outline.BorderBrush = Ink("#08877C");
            state.Text = "พร้อมรับปุ่ม • ลองกดปุ่มบนคีย์บอร์ด";
            resume.Visibility = Visibility.Collapsed;
        };

        var pressed = new HashSet<Key>();
        var seen = new HashSet<Key>();
        panel.LostKeyboardFocus += (_, _) =>
        {
            foreach (var k in pressed) keys[k].Background = seen.Contains(k) ? Brushes.LightGreen : Brushes.White;
            pressed.Clear();
            outline.BorderBrush = Ink("#C8D6DE");
            state.Text = "พักการทดสอบ • คลิกแผงเพื่อรับปุ่มอีกครั้ง";
            resume.Visibility = Visibility.Visible;
        };
        void KeyEvent(KeyEventArgs e, bool down)
        {
            if (!panel.IsKeyboardFocused) return;
            var k = e.Key == Key.System ? e.SystemKey : e.Key;
            if (!down && !pressed.Contains(k)) return;
            var box = keys.TryGetValue(k, out var existing) ? existing : Add(k, extra);
            box.Background = down ? Brushes.PeachPuff : Brushes.LightGreen;
            if (down) pressed.Add(k);
            else { pressed.Remove(k); seen.Add(k); }
            state.Text = $"ปล่อยแล้ว {seen.Count}   •   ยังไม่ครบ {keys.Count - seen.Count}   •   กดอยู่ {pressed.Count}"
                + (e.IsRepeat ? "   •   พบการกดซ้ำ" : "   •   Esc เพื่อออก");
            if (k == Key.Escape && !down)
            {
                resume.Visibility = Visibility.Visible;
                resume.Focus();
            }
            e.Handled = true;
        }
        panel.PreviewKeyDown += (_, e) => KeyEvent(e, true);
        panel.PreviewKeyUp += (_, e) => KeyEvent(e, false);
        leave = () =>
        {
            if (panel.IsKeyboardFocused) Keyboard.ClearFocus();
        };
        Page.Children.Add(outline);
        var controls = new WrapPanel();
        controls.Children.Add(resume);
        controls.Children.Add(state);
        Page.Children.Add(controls);
    }

    private void TouchPanel()
    {
        var pad = new Border { Background = Ink("#E5F5F3"), Height = 145, IsManipulationEnabled = true };
        var state = Label("วางนิ้วแล้วเลื่อนตัวชี้");
        int left = 0, right = 0, wheel = 0;
        void Update(Point p) => state.Text = $"X {p.X:0}   Y {p.Y:0}     ซ้าย {left}    ขวา {right}    เลื่อน {wheel}";
        pad.MouseMove += (_,e) => Update(e.GetPosition(pad));
        pad.MouseDown += (_,e) => { if (e.ChangedButton == MouseButton.Left) left++; if (e.ChangedButton == MouseButton.Right) right++; Update(e.GetPosition(pad)); };
        pad.PreviewMouseWheel += (_,e) => { wheel++; Update(e.GetPosition(pad)); e.Handled = true; };
        pad.ManipulationDelta += (_,e) => state.Text = $"Zoom {e.CumulativeManipulation.Scale.X:F2}";
        pad.Child = state;
        Page.Children.Add(pad);
    }

    private void UsbPanel()
    {
        var info = Label("กำลังอ่านรายการอุปกรณ์ USB");
        Page.Children.Add(info);
        DeviceWatcher watcher;
        try
        {
            watcher = DeviceInformation.CreateWatcher("System.Devices.InterfaceClassGuid:=\"{A5DCBF10-6530-11D2-901F-00C04FB951ED}\"");
        }
        catch (Exception ex) { info.Text = ex.Message; return; }
        bool ready = false, closed = false;
        void Update(string text) => Dispatcher.InvokeAsync(() => { if (!closed) info.Text = text; });
        watcher.EnumerationCompleted += (_, _) => { ready = true; Update("พร้อม • เสียบอุปกรณ์ทดสอบ"); };
        watcher.Added += (_, d) => { if (ready) Update($"เชื่อมต่อแล้ว · {d.Name} · {DateTime.Now:T}"); };
        watcher.Removed += (_, _) => { if (ready) Update($"ถอดอุปกรณ์แล้ว · {DateTime.Now:T}"); };
        leave = () =>
        {
            closed = true;
            if (watcher.Status is DeviceWatcherStatus.Started or DeviceWatcherStatus.EnumerationCompleted) watcher.Stop();
        };
        try { watcher.Start(); } catch (Exception ex) { info.Text = ex.Message; }
    }

    private void ChargerPanel()
    {
        var info = Label("กำลังอ่านสถานะไฟ");
        Page.Children.Add(info);
        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        bool busy = false;
        timer.Tick += async (_, _) =>
        {
            if (busy) return;
            busy = true;
            try
            {
                var online = PowerStatusNative.IsAcOnline();
                var batteries = await Task.Run(BatteryNative.ReadBatteries);
                info.Text = (online switch { true => "เสียบไฟ", false => "ใช้แบตเตอรี่", _ => "ไม่ทราบสถานะสาย" })
                    + "   ·   " + string.Join(", ", batteries.Select(b => b.PowerState?.ToString() ?? "ไม่ทราบสถานะ"));
            }
            catch (Exception ex) { info.Text = ex.Message; }
            finally { busy = false; }
        };
        timer.Start();
        leave = timer.Stop;
    }
}
