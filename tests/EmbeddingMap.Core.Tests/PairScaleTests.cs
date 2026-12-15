using EmbeddingMap.Core;
using Xunit;

namespace EmbeddingMap.Core.Tests;

public class PairScaleTests
{
    // Five unit vectors at 0, 10, 20, 60 and 90 degrees: ten pairs with known cosines.
    private static readonly float[][] Vectors =
        [.. new[] { 0.0, 10, 20, 60, 90 }.Select(degrees => new[] { (float)Math.Cos(degrees * Math.PI / 180), (float)Math.Sin(degrees * Math.PI / 180) })];

    [Fact]
    public void It_is_built_from_every_pair_once()
    {
        Assert.Equal(10, PairScale.Of(Vectors).Pairs);
    }

    [Fact]
    public void The_closest_pair_is_in_the_top_share_and_the_farthest_counts_every_pair()
    {
        var scale = PairScale.Of(Vectors);

        // 10 degrees apart: two pairs (0-10 and 10-20), the closest in the set.
        Assert.Equal(0.2, scale.ShareAtOrAbove(Math.Cos(10 * Math.PI / 180) - 1e-6), 6);
        // 90 degrees apart (0-90) is the farthest pair, so every pair is at least as similar.
        Assert.Equal(1, scale.ShareAtOrAbove(Math.Cos(90 * Math.PI / 180) - 1e-6), 6);
    }

    [Fact]
    public void A_similarity_above_every_pair_reads_top_one_percent()
    {
        var scale = PairScale.Of(Vectors);

        Assert.Equal(0, scale.ShareAtOrAbove(1.01));
        Assert.Equal(1, scale.TopPercent(1.01));
    }

    [Fact]
    public void Top_percent_rounds_up()
    {
        var scale = PairScale.Of(Vectors);

        Assert.Equal(20, scale.TopPercent(Math.Cos(10 * Math.PI / 180) - 1e-6));
    }

    [Fact]
    public void An_empty_set_does_not_fail()
    {
        Assert.Equal(100, PairScale.Of([]).TopPercent(0.5));
    }
}
