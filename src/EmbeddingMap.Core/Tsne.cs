namespace EmbeddingMap.Core;

/// <summary>
/// t-SNE down to two dimensions (van der Maaten and Hinton, 2008). Where PCA keeps the directions of largest spread,
/// t-SNE tries to keep each text's nearest neighbours near it on the map, which is what the page is about. Distances
/// between far apart groups mean little on a t-SNE map: only the neighbourhoods do.
/// </summary>
/// <remarks>
/// This is the exact version, which compares every pair: fine for a hundred texts, too slow for many thousands. It
/// starts from the PCA layout and uses no random numbers, so the same vectors always give the same map.
/// </remarks>
public static class Tsne
{
    private const int ExaggerationIterations = 250;
    private const double Exaggeration = 12;

    /// <param name="vectors">The embeddings, all the same length.</param>
    /// <param name="perplexity">Roughly how many neighbours each text pays attention to. Must be below the number of texts.</param>
    /// <param name="iterations">Gradient descent steps.</param>
    /// <param name="learningRate">
    /// The size of each step. Small sets need small steps: with 64 texts a step of 100 sent some points far off the map.
    /// </param>
    public static IReadOnlyList<Point2D> To2D(
        IReadOnlyList<float[]> vectors, double perplexity = 10, int iterations = 3000, double learningRate = 20)
    {
        var n = vectors.Count;
        if (n < 3)
        {
            return Pca.To2D(vectors).Points;
        }

        perplexity = Math.Min(perplexity, (n - 1) / 3.0);
        var p = JointProbabilities(vectors, perplexity);
        var y = StartingLayout(vectors);

        var gradient = new double[n, 2];
        var update = new double[n, 2];
        var gains = new double[n, 2];
        for (var i = 0; i < n; i++)
        {
            gains[i, 0] = gains[i, 1] = 1;
        }

        var q = new double[n, n];
        for (var step = 0; step < iterations; step++)
        {
            var exaggeration = step < ExaggerationIterations ? Exaggeration : 1;
            var momentum = step < ExaggerationIterations ? 0.5 : 0.8;

            // Student t similarities on the map: 1 / (1 + squared distance).
            double sum = 0;
            for (var i = 0; i < n; i++)
            {
                for (var j = i + 1; j < n; j++)
                {
                    var dx = y[i, 0] - y[j, 0];
                    var dy = y[i, 1] - y[j, 1];
                    var value = 1 / (1 + (dx * dx) + (dy * dy));
                    q[i, j] = q[j, i] = value;
                    sum += 2 * value;
                }
            }

            for (var i = 0; i < n; i++)
            {
                double gx = 0, gy = 0;
                for (var j = 0; j < n; j++)
                {
                    if (i == j)
                    {
                        continue;
                    }

                    var force = ((exaggeration * p[i, j]) - (q[i, j] / sum)) * q[i, j];
                    gx += force * (y[i, 0] - y[j, 0]);
                    gy += force * (y[i, 1] - y[j, 1]);
                }

                gradient[i, 0] = 4 * gx;
                gradient[i, 1] = 4 * gy;
            }

            for (var i = 0; i < n; i++)
            {
                for (var d = 0; d < 2; d++)
                {
                    // Speed up while the gradient keeps its sign, slow down when it flips.
                    gains[i, d] = Math.Sign(gradient[i, d]) != Math.Sign(update[i, d])
                        ? gains[i, d] + 0.2
                        : Math.Max(gains[i, d] * 0.8, 0.01);
                    update[i, d] = (momentum * update[i, d]) - (learningRate * gains[i, d] * gradient[i, d]);
                    y[i, d] += update[i, d];
                }
            }

            Recenter(y);
        }

        return [.. Enumerable.Range(0, n).Select(i => new Point2D(y[i, 0], y[i, 1]))];
    }

    // For each text, a Gaussian over the others whose width gives the chosen perplexity. Then made symmetric.
    private static double[,] JointProbabilities(IReadOnlyList<float[]> vectors, double perplexity)
    {
        var n = vectors.Count;
        var distances = new double[n, n];
        for (var i = 0; i < n; i++)
        {
            for (var j = i + 1; j < n; j++)
            {
                double sum = 0;
                for (var k = 0; k < vectors[i].Length; k++)
                {
                    var diff = vectors[i][k] - (double)vectors[j][k];
                    sum += diff * diff;
                }

                distances[i, j] = distances[j, i] = sum;
            }
        }

        var target = Math.Log(perplexity);
        var conditional = new double[n, n];
        var row = new double[n];
        for (var i = 0; i < n; i++)
        {
            // Binary search on the precision until the entropy of the row matches log(perplexity).
            double beta = 1, low = 0, high = double.PositiveInfinity;
            for (var attempt = 0; attempt < 200; attempt++)
            {
                double sum = 0, weighted = 0;
                for (var j = 0; j < n; j++)
                {
                    row[j] = i == j ? 0 : Math.Exp(-beta * distances[i, j]);
                    sum += row[j];
                    weighted += row[j] * distances[i, j];
                }

                if (sum == 0)
                {
                    high = beta;
                    beta = (low + high) / 2;
                    continue;
                }

                var entropy = Math.Log(sum) + (beta * weighted / sum);
                for (var j = 0; j < n; j++)
                {
                    conditional[i, j] = row[j] / sum;
                }

                if (Math.Abs(entropy - target) < 1e-5)
                {
                    break;
                }

                if (entropy > target)
                {
                    low = beta;
                    beta = double.IsPositiveInfinity(high) ? beta * 2 : (beta + high) / 2;
                }
                else
                {
                    high = beta;
                    beta = (beta + low) / 2;
                }
            }
        }

        var joint = new double[n, n];
        for (var i = 0; i < n; i++)
        {
            for (var j = 0; j < n; j++)
            {
                joint[i, j] = Math.Max((conditional[i, j] + conditional[j, i]) / (2 * n), 1e-12);
            }
        }

        return joint;
    }

    // The PCA layout, shrunk so the first steps are not dominated by it. A common start that needs no random numbers.
    private static double[,] StartingLayout(IReadOnlyList<float[]> vectors)
    {
        var points = Pca.To2D(vectors).Points;
        var spread = Math.Sqrt(points.Average(point => (point.X * point.X) + (point.Y * point.Y)));
        var scale = spread > 0 ? 1e-4 / spread : 0;
        var y = new double[points.Count, 2];
        for (var i = 0; i < points.Count; i++)
        {
            y[i, 0] = points[i].X * scale;
            y[i, 1] = points[i].Y * scale;
        }

        return y;
    }

    private static void Recenter(double[,] y)
    {
        var n = y.GetLength(0);
        double mx = 0, my = 0;
        for (var i = 0; i < n; i++)
        {
            mx += y[i, 0];
            my += y[i, 1];
        }

        for (var i = 0; i < n; i++)
        {
            y[i, 0] -= mx / n;
            y[i, 1] -= my / n;
        }
    }
}
