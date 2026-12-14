using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Windows.Controls;
using LapAudit.Contracts;

namespace LapAudit.App;

public partial class MainWindow
{
    // Network diagnostics require an explicit click. Only the local gateway is pinged.
    private void NetworkCheck()
    {
        var host = new TextBox { MaxLength = 253 };
        var detail = Label("ทดสอบเสริม • ระบบจะส่ง ping 3 ครั้งไปยัง gateway และค้น DNS เฉพาะชื่อที่กรอก");
        var cancel = new CancellationTokenSource();
        var token = cancel.Token;
        leave = () => { cancel.Cancel(); cancel.Dispose(); };
        Page.Children.Add(Label("ชื่อโฮสต์ที่อนุญาตให้ตรวจ DNS (เว้นว่างได้)"));
        Page.Children.Add(host);
        Page.Children.Add(detail);
        var run = Btn("ตรวจเครือข่ายที่อนุญาต", null);
        run.Click += async (_, _) =>
        {
            var name = host.Text.Trim();
            if (name.Length > 0 && Uri.CheckHostName(name) != UriHostNameType.Dns)
            {
                detail.Text = "กรอกเฉพาะชื่อโฮสต์";
                return;
            }
            run.IsEnabled = false;
            detail.Text = "กำลังทดสอบ…";
            var readings = new List<Measurement>();
            var status = ResultStatus.Inconclusive;
            try
            {
                var gateway = NetworkInterface.GetAllNetworkInterfaces()
                    .Where(x => x.OperationalStatus == OperationalStatus.Up &&
                        x.NetworkInterfaceType is NetworkInterfaceType.Ethernet or NetworkInterfaceType.Wireless80211)
                    .SelectMany(x => x.GetIPProperties().GatewayAddresses).Select(g => g.Address)
                    .FirstOrDefault(a => a.AddressFamily == AddressFamily.InterNetwork && !a.Equals(IPAddress.Any));
                if (gateway == null) { detail.Text = "ไม่พบ IPv4 gateway"; }
                else
                {
                    using var ping = new Ping();
                    int replies = 0;
                    for (int i = 0; i < 3; i++)
                    {
                        token.ThrowIfCancellationRequested();
                        var response = await ping.SendPingAsync(gateway, 1000);
                        if (response.Status == IPStatus.Success) replies++;
                    }
                    readings.Add(Measurement.Number("GatewayPacketLoss", (3 - replies) * 100.0 / 3, "%", "ICMP"));
                    detail.Text = $"Gateway ตอบ {replies}/3 ครั้ง";
                    if (name.Length > 0)
                    {
                        token.ThrowIfCancellationRequested();
                        var addresses = await Dns.GetHostAddressesAsync(name, token).WaitAsync(TimeSpan.FromSeconds(5), token);
                        readings.Add(Measurement.Number("ResolvedAddressCount", addresses.Length, "count", "DNS"));
                        detail.Text += $" · DNS พบ {addresses.Length} รายการ";
                    }
                    status = replies == 3 ? ResultStatus.Pass : ResultStatus.Inconclusive;
                }
            }
            catch (OperationCanceledException) { return; }
            catch (Exception) { detail.Text = "ตรวจเครือข่ายไม่สำเร็จ ตรวจการเชื่อมต่อและสิทธิ์"; }
            finally { run.IsEnabled = true; }
            if (!token.IsCancellationRequested)
                session.Record(new InspectionResult
                {
                    TestId = TestIds.NetworkCheck, RequirementId = "FR-023", Title = "Local network check",
                    Status = status, Source = ".NET NetworkInformation", Mode = ResultMode.Automatic,
                    Measurements = readings, Notes = detail.Text, RuleVersion = rules.Version
                });
        };
        Page.Children.Add(run);
    }
}
