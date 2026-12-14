using LapAudit.Core;

namespace LapAudit.UnitTests;

public class ReportPathBuilderTests
{
    [Theory]
    [InlineData("HP", "Victus 16-s1xxx", "CND51103M7", "hp-victus-16-s1xxx-cnd51103m7")]
    [InlineData("LENOVO", "21CB", null, "lenovo-21cb")]
    [InlineData(null, "Default string", "To be filled by O.E.M.", "unknown-device")]
    [InlineData("", " ", "", "unknown-device")]
    public void BuildDeviceFolderName_ProducesSafeStableNames(
        string? manufacturer,
        string? model,
        string? serial,
        string expected)
    {
        Assert.Equal(expected, ReportPathBuilder.BuildDeviceFolderName(manufacturer, model, serial));
    }

    [Theory]
    [InlineData("To be filled by O.E.M.")]
    [InlineData("Default string")]
    [InlineData("None")]
    [InlineData("n/a")]
    [InlineData("")]
    [InlineData(null)]
    public void IsUsableSerial_RejectsOemPlaceholders(string? serial)
    {
        Assert.False(ReportPathBuilder.IsUsableSerial(serial));
    }

    [Fact]
    public void BuildDeviceFolderName_StripsPathSeparatorsAndInvalidCharacters()
    {
        var name = ReportPathBuilder.BuildDeviceFolderName("A/B", @"C:\D*E?F", null);

        Assert.DoesNotContain('/', name);
        Assert.DoesNotContain('\\', name);
        Assert.DoesNotContain('*', name);
        Assert.DoesNotContain('?', name);
        Assert.DoesNotContain(':', name);
    }

    [Fact]
    public void BuildSessionFolderName_IsSortableAndIncludesSessionId()
    {
        var started = new DateTimeOffset(2026, 12, 14, 13, 54, 9, TimeSpan.FromHours(7));

        var name = ReportPathBuilder.BuildSessionFolderName(started, "1dba12c3ffff4aaa");

        Assert.StartsWith("20261214-135409-", name, StringComparison.Ordinal);
        Assert.Contains("1dba12c3", name, StringComparison.Ordinal);
    }

    [Fact]
    public void TwoSessionsInTheSameSecond_GetDistinctFolders()
    {
        var started = DateTimeOffset.UtcNow;

        var first = ReportPathBuilder.BuildSessionFolderName(started, "aaaaaaaa1111");
        var second = ReportPathBuilder.BuildSessionFolderName(started, "bbbbbbbb2222");

        Assert.NotEqual(first, second);
    }
}
