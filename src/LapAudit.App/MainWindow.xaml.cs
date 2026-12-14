using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using LapAudit.Contracts;
using LapAudit.Core;
using LapAudit.Diagnostics.Engine;
using LapAudit.Reporting;
using LapAudit.Windows.Providers;
using Microsoft.Win32;

namespace LapAudit.App;

public partial class MainWindow : Window
{
    [STAThread]
    public static void Main()
    {
        var app = new Application();
        app.Run(new MainWindow());
    }

    private readonly InspectionRuleSet rules = InspectionRuleSet.Default;
    private readonly IScanModule[] modules = WindowsScan.CreateModules(InspectionRuleSet.Default);
    private InspectionSession session = null!;
    private DeviceIdentity? device;
    private InspectionReport? report;
    private CancellationTokenSource? active;
    private bool scanning, cancelled, saved;
    private int page, current;
    private readonly TextBox asset = new(), technician = new(), summary = new();
    private Action? leave;
    private readonly string[] sections = ["01    สแกนระบบ", "02    ทดสอบอุปกรณ์", "03    สภาพภายนอก", "04    สรุปผล", "＋    อุปกรณ์เสริม"];

    public MainWindow()
    {
        InitializeComponent();
        Loaded += async (_, _) => await Start();
        Closing += (_, e) =>
        {
            if (!Actions.IsEnabled) { e.Cancel = true; return; }
            if (IsVisible && !saved && session?.Results.Count > 0 && !Confirm("ปิดโดยไม่บันทึกผลตรวจรอบนี้?"))
                e.Cancel = true;
        };
        Closed += (_, _) => { active?.Cancel(); leave?.Invoke(); };
    }

    private bool Confirm(string text) => MessageBox.Show(this, text, "LapAudit",
        MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) == MessageBoxResult.Yes;

    private static SolidColorBrush Ink(string color) =>
        new((Color)ColorConverter.ConvertFromString(color));

    private static TextBlock Label(string text, int size = 15, string color = "#294759") =>
        new() { Text = text, FontSize = size, TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 5, 0, 5), Foreground = Ink(color) };

    private static Button Btn(string caption, Action? click, bool primary = false)
    {
        var button = new Button { Content = caption };
        if (primary)
        {
            button.Background = Ink("#08756C");
            button.Foreground = Brushes.White;
            button.BorderBrush = button.Background;
        }
        if (click != null) button.Click += (_, _) => click();
        return button;
    }

    private void Heading(string text) => Page.Children.Add(Label(text, 23, "#102D3C"));

    private async void NewInspection(object sender, RoutedEventArgs e)
    {
        if (saved || Confirm("ล้างผลรอบปัจจุบันแล้วเริ่มตรวจใหม่?")) await Start();
    }

    internal async Task Start()
    {
        leave?.Invoke();
        leave = null;
        session = new InspectionSession(Guid.NewGuid().ToString("N"), DateTimeOffset.Now);
        device = null;
        report = null;
        saved = false;
        asset.IsReadOnly = technician.IsReadOnly = false;
        summary.IsReadOnly = false;
        summary.Clear();
        asset.Clear();
        technician.Clear();
        SessionLabel.Text = $"SESSION   {session.SessionId[..8].ToUpperInvariant()}\n{session.StartedAt:dd MMM yyyy  HH:mm}";
        foreach (var item in checks.Take(12)) Record(item, ResultStatus.NotTested, "");
        await Scan();
    }

    private async Task Scan()
    {
        scanning = true;
        cancelled = false;
        NewButton.IsEnabled = false;
        Device.Text = "กำลังอ่านข้อมูลเครื่อง";
        Message.Text = "อ่านข้อมูลด้วยสิทธิ์ปัจจุบัน";
        Progress.Value = 0;
        ShowPage(0);
        try
        {
            device = await Task.Run(() => new SystemInventoryProvider().ReadIdentity()).WaitAsync(TimeSpan.FromSeconds(15));
            Device.Text = $"{device.Manufacturer} {device.Model}   ·   {device.OsCaption}";
            session.Record(new InspectionResult
            {
                TestId = TestIds.SystemInventory, RequirementId = "FR-010", Title = "System inventory",
                Status = device.Model == null ? ResultStatus.Inconclusive : ResultStatus.Pass,
                Mode = ResultMode.Automatic, Source = "WMI", Measurements = device.Fields, RuleVersion = rules.Version
            });
            for (var i = 0; i < modules.Length; i++)
            {
                var module = modules[i];
                session.Record(new InspectionResult
                {
                    TestId = module.ModuleId, RequirementId = module.RequirementId,
                    Source = "LapAudit", Mode = ResultMode.Automatic, Status = ResultStatus.NotTested,
                    ReasonCode = cancelled ? "CANCELLED" : "SKIPPED", RuleVersion = rules.Version
                });
                if (cancelled) continue;
                using var token = new CancellationTokenSource();
                active = token;
                Message.Text = $"กำลังสแกน   {i + 1} / {modules.Length}   ·   {module.ModuleId}";
                try
                {
                    var outcome = (await new ScanRunner([module], rules).RunAsync(cancellationToken: token.Token)).Single();
                    token.Token.ThrowIfCancellationRequested();
                    session.RecordCapability(outcome.Capability);
                    session.Record(outcome.Result);
                }
                catch (OperationCanceledException) when (token.IsCancellationRequested) { }
                finally { active = null; }
                Progress.Value = (i + 1) * 100.0 / modules.Length;
                ShowPage(0);
            }
            Message.Text = cancelled ? "หยุดสแกนแล้ว • รายการที่เหลือยังไม่ได้ตรวจ" :
                "สแกนเสร็จแล้ว • เปิดแต่ละรายการเพื่อดูค่าที่อ่านได้";
        }
        catch (Exception ex)
        {
            device = null;
            Message.Text = "อ่านข้อมูลไม่สำเร็จ • " + ex.Message;
        }
        finally
        {
            scanning = false;
            NewButton.IsEnabled = true;
            ShowPage(0);
        }
    }

    private void ShowPage(int index)
    {
        leave?.Invoke();
        leave = null;
        page = index;
        Page.Children.Clear();
        Actions.Children.Clear();
        Nav.Children.Clear();
        Scroll.ScrollToTop();
        for (var i = 0; i < sections.Length; i++)
        {
            int target = i;
            var b = Btn(sections[i], () => { current = target switch { 2 => 8, 4 => 12, _ => 0 }; ShowPage(target); });
            b.HorizontalContentAlignment = HorizontalAlignment.Left;
            b.Foreground = Brushes.White;
            b.Background = Ink(i == index ? "#106C68" : "#102D3C");
            b.BorderBrush = b.Background;
            b.IsEnabled = !scanning && device != null && report == null;
            Nav.Children.Add(b);
        }
        UpdateCounter();
        if (index == 3) Message.Text = "ตรวจรายการค้างก่อนปิดรอบ • เปิดแต่ละรายการเพื่อแก้หมายเหตุ";
        if (index == 0 && !scanning && device != null) Message.Text = cancelled ? "หยุดสแกนแล้ว • รายการที่เหลือยังไม่ได้ตรวจ" : "เปิดแต่ละรายการเพื่อดูค่าและแหล่งข้อมูล";
        if (index is 1 or 2 or 4)
        {
            Guided();
            return;
        }
        if (index == 0)
        {
            Heading("ผลสแกนอัตโนมัติ");
            if (scanning)
            {
                Actions.Children.Add(Btn("ข้ามรายการนี้", () => active?.Cancel()));
                Actions.Children.Add(Btn("หยุดสแกน", () => { cancelled = true; active?.Cancel(); }));
            }
            else
            {
                Actions.Children.Add(Btn("สแกนอีกครั้ง", async () => await Scan()));
                if (device != null) Actions.Children.Add(Btn("ทดสอบอุปกรณ์  →", () => { current = 0; ShowPage(1); }, true));
            }
        }
        else
        {
            var verdict = VerdictCalculator.Calculate(session.Results, rules);
            Heading("สรุปผล  ·  " + verdict.Verdict);
            var pending = checks.Where(c => rules.RequiredTestIds.Contains(c.Id)
                && session.GetResult(c.Id)?.Status is ResultStatus.NotTested or ResultStatus.NotSupported or ResultStatus.Inconclusive);
            if (pending.Any())
                Page.Children.Add(Label("ยังสรุปไม่ได้ • " + string.Join(", ", pending.Select(x => x.Title)), 14, "#91411D"));
            Page.Children.Add(Label(string.Join("    ", session.Results.GroupBy(x => x.Status).Select(g => $"{g.Key}  {g.Count()}"))));
            Page.Children.Add(Label("ข้อมูลเสริม • รายงานมี Serial และข้อมูลเครื่อง เลือกที่เก็บที่ควบคุมการเข้าถึงได้", 14));
            Page.Children.Add(Label("Asset tag"));
            Page.Children.Add(asset);
            Page.Children.Add(Label("ผู้ตรวจ"));
            Page.Children.Add(technician);
            Page.Children.Add(Label("หมายเหตุประจำเครื่อง"));
            Page.Children.Add(summary);
            asset.IsReadOnly = technician.IsReadOnly = summary.IsReadOnly = report != null;
            Actions.Children.Add(Btn("บันทึกข้างโปรแกรม", () => Export(AppContext.BaseDirectory), true));
            Actions.Children.Add(Btn("เลือกโฟลเดอร์…", () =>
            {
                var picker = new OpenFolderDialog();
                if (picker.ShowDialog(this) == true) Export(picker.FolderName);
            }));
        }
        foreach (var result in session.Results.OrderBy(x => x.Mode).Where(x => index != 0 || x.Mode == ResultMode.Automatic))
        {
            var info = new StackPanel();
            info.Children.Add(Label($"{result.Mode}  ·  {result.Source}  ·  {result.RecordedAt.LocalDateTime:T}  {result.ReasonCode}", 13));
            if (result.Notes != null) info.Children.Add(Label(result.Notes));
            foreach (var m in result.Measurements)
                info.Children.Add(Label($"{m.Name}    {m.DisplayValue ?? m.NumericValue?.ToString("0.##") ?? m.ReasonCode ?? "—"} {m.Unit}    ·    {m.Source ?? result.Source}", 14));
            var pos = Array.FindIndex(checks, c => c.Id == result.TestId);
            if (pos >= 0 && report == null)
                info.Children.Add(Btn("ตรวจซ้ำ / แก้หมายเหตุ", () => { current = pos; ShowPage(pos < 8 ? 1 : pos < 12 ? 2 : 4); }));
            Page.Children.Add(new Expander
            {
                Header = Label($"{result.Status}     {result.Title ?? result.TestId}", 15,
                    result.Status == ResultStatus.Pass ? "#08756C" : "#91411D"),
                Content = info, Padding = new Thickness(12, 4, 0, 8), BorderBrush = Ink("#E2ECEF"),
                BorderThickness = new Thickness(0,0,0,1)
            });
        }
    }

    private void UpdateCounter() => Counter.Text =
        $"รายการหลัก   {session.Results.Count(x => x.Mode == ResultMode.Manual && rules.RequiredTestIds.Contains(x.TestId) && x.Status != ResultStatus.NotTested)} / 12";

    private void Export(string folder)
    {
        if (report == null)
        {
            if (!Confirm("ปิดรอบและบันทึก HTML กับ JSON? หลังปิดรอบจะไม่สามารถแก้ผลได้")) return;
            FinalizeSession();
        }
        _ = WriteReport(folder);
    }

    internal void FinalizeSession()
    {
        session.Operator = new OperatorContext { TechnicianId = technician.Text.Trim(), AssetTag = asset.Text.Trim(), Notes = summary.Text.Trim() };
        report = session.FinalizeReport(device!, AppInfo.AppVersion, rules, DateTimeOffset.Now);
        ShowPage(3);
    }

    internal async Task WriteReport(string folder)
    {
        ArgumentNullException.ThrowIfNull(report);
        Actions.IsEnabled = NewButton.IsEnabled = false;
        try
        {
            var result = await Task.Run(() => new ReportExporter().Export(report, folder));
            Message.Text = result.Success ? "บันทึกแล้ว • " + result.ReportDirectory :
                "บันทึกไม่ได้ เลือกโฟลเดอร์อื่น • " + result.Message;
            saved |= result.Success;
        }
        catch (Exception ex) { Message.Text = "ลองเลือกที่เก็บใหม่ • " + ex.Message; }
        finally { Actions.IsEnabled = NewButton.IsEnabled = true; }
    }
}
