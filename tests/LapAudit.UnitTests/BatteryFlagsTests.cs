using LapAudit.Windows.Native;

namespace LapAudit.UnitTests;

public class BatteryFlagsTests
{
    [Theory]
    [InlineData(1, true, false, false)]
    [InlineData(2, false, true, false)]
    [InlineData(4, false, false, true)]
    [InlineData(5, true, false, true)]
    [InlineData(10, false, true, false)]
    public void DecodesIndependentFlags(int bits, bool online, bool discharge, bool charging)
    {
        var reading = new BatteryNative.BatteryReading
        {
            DevicePath = "test",
            PowerState = (BatteryNative.PowerFlags)bits
        };
        Assert.Equal(online, reading.AcOnline);
        Assert.Equal(discharge, reading.Discharging);
        Assert.Equal(charging, reading.Charging);
        Assert.Equal(bits == 10, reading.Critical);
    }

    [Fact]
    public void MissingStatusIsNotAnEmptyBattery()
    {
        var reading = new BatteryNative.BatteryReading { DevicePath = "test", FullChargedCapacityMWh = 100 };
        Assert.Null(reading.ChargePercent);
        Assert.Equal(0, (reading with { PowerState = BatteryNative.PowerFlags.Discharging }).ChargePercent);
    }
}
