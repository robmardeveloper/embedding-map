namespace EmbeddingMap.Core;

/// <summary>
/// Places text labels next to their points so they do not cover each other. A sentence and its translation often sit
/// almost on top of each other, and two labels to the right of both would overlap.
/// </summary>
public static class LabelPlacer
{
    // Roughly how wide a character is, as a share of the font size, for the sans-serif fonts the page uses.
    private const double CharWidth = 0.55;

    /// <summary>
    /// Returns where each label's text starts (left end of its baseline), in the same units as the points. The first
    /// label keeps the usual place, to the right of its point. Each next one takes the first of a few places around
    /// its point that does not overlap the labels already placed, or the usual place if none is free.
    /// </summary>
    public static IReadOnlyList<Point2D> Place(
        IReadOnlyList<Point2D> points, IReadOnlyList<int> lengths, double fontSize = 13, double gap = 10)
    {
        var boxes = new List<Box>();
        var result = new Point2D[points.Count];
        for (var i = 0; i < points.Count; i++)
        {
            var width = lengths[i] * fontSize * CharWidth;
            var candidates = Candidates(points[i], width, fontSize, gap).ToList();
            var chosen = candidates.FirstOrDefault(c => !boxes.Any(b => b.Overlaps(BoxAt(c, width, fontSize))), candidates[0]);
            boxes.Add(BoxAt(chosen, width, fontSize));
            result[i] = chosen;
        }

        return result;
    }

    // Right of the point first, then above and below on the right, then the same on the left.
    private static IEnumerable<Point2D> Candidates(Point2D p, double width, double fontSize, double gap)
    {
        double middle = fontSize * 0.3, up = -fontSize * 0.8, down = fontSize * 1.4;
        foreach (var dx in new[] { gap, -gap - width })
        {
            foreach (var dy in new[] { middle, up, down })
            {
                yield return new Point2D(p.X + dx, p.Y + dy);
            }
        }

        yield return new Point2D(p.X + gap, p.Y + up - fontSize);
        yield return new Point2D(p.X + gap, p.Y + down + fontSize);
    }

    // The text stands on its baseline: most of it above, a little below for letters like "g" and "y".
    private static Box BoxAt(Point2D start, double width, double fontSize) =>
        new(start.X, start.Y - (fontSize * 0.8), start.X + width, start.Y + (fontSize * 0.25));

    private readonly record struct Box(double Left, double Top, double Right, double Bottom)
    {
        public bool Overlaps(Box other) =>
            Left < other.Right && other.Left < Right && Top < other.Bottom && other.Top < Bottom;
    }
}
