namespace EmbeddingMap.Core;

/// <summary>
/// Puts a similarity in context: how it compares with every pair of texts in the same set. With this model almost
/// every pair scores between 0.7 and 0.95, so a raw 0.90 says little on its own. Being in the top 2% of pairs says
/// much more, and it reads the same way in every set.
/// </summary>
public sealed class PairScale
{
    private readonly double[] sorted;

    private PairScale(double[] sorted) => this.sorted = sorted;

    /// <summary>The number of pairs the scale was built from.</summary>
    public int Pairs => sorted.Length;

    /// <summary>Builds the scale from every pair of distinct vectors in a set.</summary>
    public static PairScale Of(IReadOnlyList<float[]> vectors)
    {
        var similarities = new List<double>(vectors.Count * (vectors.Count - 1) / 2);
        for (var i = 0; i < vectors.Count; i++)
        {
            for (var j = i + 1; j < vectors.Count; j++)
            {
                similarities.Add(Similarity.Cosine(vectors[i], vectors[j]));
            }
        }

        var sorted = similarities.ToArray();
        Array.Sort(sorted);
        return new PairScale(sorted);
    }

    /// <summary>The share of pairs in the set that are at least as similar as <paramref name="similarity"/>, from 0 to 1.</summary>
    public double ShareAtOrAbove(double similarity)
    {
        if (sorted.Length == 0)
        {
            return 1;
        }

        // The first index whose value is not below the similarity: everything from there up is at or above it.
        int low = 0, high = sorted.Length;
        while (low < high)
        {
            var middle = (low + high) / 2;
            if (sorted[middle] < similarity)
            {
                low = middle + 1;
            }
            else
            {
                high = middle;
            }
        }

        return (sorted.Length - low) / (double)sorted.Length;
    }

    /// <summary>
    /// The percentage shown as "Top N%": the share of pairs at least as similar, rounded up to a whole number so that
    /// the closest pair of all reads "Top 1%" and not "Top 0%".
    /// </summary>
    public int TopPercent(double similarity) =>
        Math.Clamp((int)Math.Ceiling(ShareAtOrAbove(similarity) * 100 - 1e-9), 1, 100);
}
