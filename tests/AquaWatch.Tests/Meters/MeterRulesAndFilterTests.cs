using AquaWatch.Core.Enums;
using AquaWatch.Core.Meters;
using AquaWatch.Core.Models;
using Xunit;

namespace AquaWatch.Tests.Meters;

public sealed class MeterRulesAndFilterTests
{
    private static readonly Meter[] Fleet =
    [
        new() { Id = 1, SerialNumber = "AQ-1001", CustomerName = "Household 01", Address = "12 River Road", ZoneId = 1, Status = MeterStatus.Active },
        new() { Id = 2, SerialNumber = "AQ-1002", CustomerName = "Household 02", Address = "4 Hill Crescent", ZoneId = 2, Status = MeterStatus.Faulty },
        new() { Id = 3, SerialNumber = "AQ-1003", CustomerName = "Household 03", Address = "9 Lake Lane", ZoneId = 2, Status = MeterStatus.Inactive },
    ];

    [Theory]
    [InlineData("AQ-1001")]
    [InlineData("aq-1001")]
    [InlineData("AQ-12345")]
    public void IsValidSerialNumber_AcceptsTheDocumentedFormat(string serial) =>
        Assert.True(MeterRules.IsValidSerialNumber(serial));

    [Theory]
    [InlineData("")]
    [InlineData("AQ-123")]
    [InlineData("XX-1001")]
    [InlineData(" AQ-1001")]
    [InlineData("AQ-1001 ")]
    [InlineData("AQ1001")]
    public void IsValidSerialNumber_RejectsEverythingElse(string serial) =>
        Assert.False(MeterRules.IsValidSerialNumber(serial));

    [Fact]
    public void IsValidSerialNumber_Null_IsInvalid() =>
        Assert.False(MeterRules.IsValidSerialNumber(null));

    [Fact]
    public void NormalizeSerialNumber_TrimsAndUppercases()
    {
        Assert.Equal("AQ-1001", MeterRules.NormalizeSerialNumber("  aq-1001 "));
    }

    [Fact]
    public void EmptyFilter_MatchesEveryMeter()
    {
        var result = new MeterFilter().Apply(Fleet);

        Assert.Equal(3, result.Count);
    }

    [Theory]
    [InlineData("aq-1002", "AQ-1002")]
    [InlineData("hill", "AQ-1002")]
    [InlineData("LAKE LANE", "AQ-1003")]
    [InlineData("household", "AQ-1001", "AQ-1002", "AQ-1003")]
    public void TextSearch_IsCaseInsensitiveAndCoversSerialCustomerAndAddress(string text, params string[] expectedSerials)
    {
        var result = new MeterFilter(Text: text).Apply(Fleet);

        Assert.Equal(expectedSerials, result.Select(m => m.SerialNumber).ToArray());
    }

    [Fact]
    public void StatusFilter_ReturnsOnlyThatStatus()
    {
        var result = new MeterFilter(Status: MeterStatus.Faulty).Apply(Fleet);

        Assert.Equal(["AQ-1002"], result.Select(m => m.SerialNumber).ToArray());
    }

    [Fact]
    public void ZoneFilter_ReturnsOnlyThatZone()
    {
        var result = new MeterFilter(ZoneId: 2).Apply(Fleet);

        Assert.Equal(["AQ-1002", "AQ-1003"], result.Select(m => m.SerialNumber).ToArray());
    }

    [Fact]
    public void CombinedFilters_MustAllMatch()
    {
        var result = new MeterFilter(Text: "lane", Status: MeterStatus.Faulty, ZoneId: 2).Apply(Fleet);

        Assert.Empty(result);
    }

    [Fact]
    public void WhitespaceOnlyText_IsTreatedAsNoSearch()
    {
        var result = new MeterFilter(Text: "   ").Apply(Fleet);

        Assert.Equal(3, result.Count);
    }
}
