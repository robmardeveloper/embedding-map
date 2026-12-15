using EmbeddingMap.Core;
using Xunit;

namespace EmbeddingMap.Core.Tests;

public class MapQualityTests
{
    // Unit vectors on a circle, at 0, 10, 20... 350 degrees: each one's nearest are its neighbours on the circle.
    private static readonly float[][] Circle =
        [.. Enumerable.Range(0, 36).Select(i => new[] { (float)Math.Cos(i * Math.PI / 18), (float)Math.Sin(i * Math.PI / 18) })];

    [Fact]
    public void A_map_that_is_the_vectors_themselves_keeps_every_neighbourhood()
    {
        var points = Circle.Select(v => new Point2D(v[0], v[1])).ToList();

        Assert.Equal(1, MapQuality.SharedNeighbors(Circle, points, k: 2), 6);
    }

    [Fact]
    public void A_shuffled_map_keeps_few_neighbourhoods()
    {
        // Each text placed where text (i * 7) mod 36 would be: its circle neighbours end up far away.
        var points = Enumerable.Range(0, 36).Select(i => new Point2D(Circle[i * 7 % 36][0], Circle[i * 7 % 36][1])).ToList();

        Assert.True(MapQuality.SharedNeighbors(Circle, points, k: 2) < 0.2);
    }
}
