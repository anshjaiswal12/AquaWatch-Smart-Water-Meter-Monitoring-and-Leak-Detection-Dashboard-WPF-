using AquaWatch.Core.Anomaly;
using AquaWatch.Core.Options;
using Xunit;

namespace AquaWatch.Tests.Anomaly;

public sealed class UsageSpikeRuleTests
{
    // Defaults used here: window 12 readings, 3 standard deviations, minimum volume 50 L.
    private static UsageSpikeRule Rule() => new(new AnomalyDetectionOptions());

    private static double[] Flat(int count, double value) => Enumerable.Repeat(value, count).ToArray();

    [Fact]
    public void Evaluate_NormalNoise_ReturnsNoFindings()
    {
        var volumes = Flat(12, 100).Select((v, i) => v + (i % 3)).Append(105).ToArray();

        Assert.Empty(Rule().Evaluate(ReadingBuilder.Volumes(ReadingBuilder.Day, volumes)));
    }

    [Fact]
    public void Evaluate_LargeReadingOnFlatBaseline_IsSpike()
    {
        var volumes = Flat(12, 10).Append(100).ToArray();

        var finding = Assert.Single(Rule().Evaluate(ReadingBuilder.Volumes(ReadingBuilder.Day, volumes)));
        Assert.Equal(ReadingBuilder.Day.AddMinutes(120), finding.StartUtc);
        Assert.Equal(1, finding.ReadingCount);
    }

    [Fact]
    public void Evaluate_FlatBaselineButBelowMinimumVolume_IsNotSpike()
    {
        // 40 L is far above the 10 L baseline but under the 50 L minimum, so it is ignored.
        var volumes = Flat(12, 10).Append(40).ToArray();

        Assert.Empty(Rule().Evaluate(ReadingBuilder.Volumes(ReadingBuilder.Day, volumes)));
    }

    [Fact]
    public void Evaluate_ReadingExactlyAtLimit_IsNotSpike()
    {
        // Flat baseline of 100 L: the deviation floor is 5% of the mean (5 L), so the limit is 100 + 3 x 5 = 115 L. The test is strictly greater than.
        var volumes = Flat(12, 100).Append(115).ToArray();

        Assert.Empty(Rule().Evaluate(ReadingBuilder.Volumes(ReadingBuilder.Day, volumes)));
    }

    [Fact]
    public void Evaluate_ReadingJustAboveLimit_IsSpike()
    {
        var volumes = Flat(12, 100).Append(115.01).ToArray();

        Assert.Single(Rule().Evaluate(ReadingBuilder.Volumes(ReadingBuilder.Day, volumes)));
    }

    [Fact]
    public void Evaluate_NotEnoughReadingsForBaseline_ReturnsNoFindings()
    {
        var volumes = Flat(5, 10).Append(500).ToArray();

        Assert.Empty(Rule().Evaluate(ReadingBuilder.Volumes(ReadingBuilder.Day, volumes)));
    }

    [Fact]
    public void Evaluate_TwoSeparatedSpikes_ReturnsTwoFindings()
    {
        // The second spike comes after 12 normal readings, so its baseline is clean again.
        var volumes = Flat(12, 10)
            .Append(100)
            .Concat(Flat(12, 10))
            .Append(100)
            .ToArray();

        Assert.Equal(2, Rule().Evaluate(ReadingBuilder.Volumes(ReadingBuilder.Day, volumes)).Count);
    }
}
