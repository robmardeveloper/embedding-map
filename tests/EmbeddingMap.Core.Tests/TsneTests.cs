using EmbeddingMap.Core;
using Xunit;

namespace EmbeddingMap.Core.Tests;

public class TsneTests
{
    // Three tight groups of ten unit vectors in 8 dimensions, each group around a different axis.
    private static float[][] Groups()
    {
        var vectors = new List<float[]>();
        for (var group = 0; group < 3; group++)
        {
            for (var i = 0; i < 10; i++)
            {
                var v = new float[8];
                v[group] = 1;
                v[3 + (i % 5)] = 0.1f * (1 + (i / 5));
                var norm = MathF.Sqrt(v.Sum(x => x * x));
                vectors.Add([.. v.Select(x => x / norm)]);
            }
        }

        return [.. vectors];
    }

    [Fact]
    public void The_same_vectors_give_the_same_map()
    {
        var first = Tsne.To2D(Groups());
        var second = Tsne.To2D(Groups());

        Assert.Equal(first, second);
    }

    [Fact]
    public void Each_point_ends_nearest_to_points_of_its_own_group()
    {
        var points = Tsne.To2D(Groups());

        for (var i = 0; i < points.Count; i++)
        {
            var nearest = Enumerable.Range(0, points.Count)
                .Where(j => j != i)
                .MinBy(j => Math.Pow(points[i].X - points[j].X, 2) + Math.Pow(points[i].Y - points[j].Y, 2));
            Assert.Equal(i / 10, nearest / 10);
        }
    }

    [Fact]
    public void It_keeps_neighbourhoods_at_least_as_well_as_pca()
    {
        var vectors = Groups();

        var tsne = MapQuality.SharedNeighbors(vectors, Tsne.To2D(vectors));
        var pca = MapQuality.SharedNeighbors(vectors, Pca.To2D(vectors).Points);

        Assert.True(tsne >= pca, $"t-SNE kept {tsne:P0} of the neighbours and PCA {pca:P0}.");
    }

    [Fact]
    public void Tiny_sets_do_not_fail()
    {
        Assert.Empty(Tsne.To2D([]));
        Assert.Equal(2, Tsne.To2D([[1f, 0f], [0f, 1f]]).Count);
    }
}
