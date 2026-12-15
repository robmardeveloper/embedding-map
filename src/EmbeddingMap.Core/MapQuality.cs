namespace EmbeddingMap.Core;

/// <summary>How faithful a 2D map is to the full embeddings.</summary>
public static class MapQuality
{
    /// <summary>
    /// The share of each text's <paramref name="k"/> closest texts (by cosine similarity on the full vectors) that are
    /// also among its <paramref name="k"/> closest points on the map, averaged over all texts. 1 means every
    /// neighbourhood is kept.
    /// </summary>
    public static double SharedNeighbors(IReadOnlyList<float[]> vectors, IReadOnlyList<Point2D> points, int k = 5)
    {
        var n = vectors.Count;
        if (n <= k)
        {
            return 1;
        }

        double total = 0;
        for (var i = 0; i < n; i++)
        {
            var near = Neighbors.Nearest(vectors, i, k).Select(match => match.Index).ToHashSet();
            var onMap = Enumerable.Range(0, n)
                .Where(j => j != i)
                .OrderBy(j => Distance(points[i], points[j]))
                .ThenBy(j => j)
                .Take(k);
            total += onMap.Count(near.Contains) / (double)k;
        }

        return total / n;
    }

    private static double Distance(Point2D a, Point2D b) => Math.Sqrt(((a.X - b.X) * (a.X - b.X)) + ((a.Y - b.Y) * (a.Y - b.Y)));
}
