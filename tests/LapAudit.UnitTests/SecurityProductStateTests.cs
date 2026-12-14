using LapAudit.Windows.Providers;

namespace LapAudit.UnitTests;

public class SecurityProductStateTests
{
    // Real value read from this machine's SecurityCenter2 while Defender was healthy.
    [Theory]
    [InlineData(0x061100u, true, true)]   // middle 0x11 = enabled, low 0x00 = current
    [InlineData(0x061110u, true, false)]  // low 0x10 = definitions stale
    [InlineData(0x060000u, false, true)]  // middle 0x00 = disabled
    [InlineData(0x000000u, false, true)]
    public void DecodeProductState_ReadsEnabledFlagFromTheMiddleByte(
        uint productState,
        bool expectedEnabled,
        bool expectedDefinitionsCurrent)
    {
        var decoded = SecurityScanModule.DecodeProductState(productState);

        Assert.Equal(expectedEnabled, decoded.Enabled);
        Assert.Equal(expectedDefinitionsCurrent, decoded.DefinitionsCurrent);
    }

    [Fact]
    public void HealthyDefenderValue_IsNotReportedAsDisabled()
    {
        // Regression: the decoder used to compare the whole middle byte against 0x10, so a
        // real 0x061100 was reported as "Disabled" while Defender was fully enabled.
        Assert.True(SecurityScanModule.DecodeProductState(0x061100).Enabled);
    }
}
