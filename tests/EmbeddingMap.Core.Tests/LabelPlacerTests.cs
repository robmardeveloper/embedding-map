using EmbeddingMap.Core;
using Xunit;

namespace EmbeddingMap.Core.Tests;

public class LabelPlacerTests
{
    [Fact]
    public void A_lone_label_goes_to_the_right_of_its_point()
    {
        var spot = LabelPlacer.Place([new Point2D(100, 100)], [20], fontSize: 10, gap: 5)[0];

        Assert.Equal(105, spot.X, 6);
        Assert.Equal(103, spot.Y, 6);
    }

    [Fact]
    public void Two_labels_of_almost_the_same_point_do_not_overlap()
    {
        Point2D[] points = [new(100, 100), new(102, 101)];

        var spots = LabelPlacer.Place(points, [30, 30], fontSize: 13);

        // Same line height and width: they overlap unless one is moved a full line up or down, or to the other side.
        var apartVertically = Math.Abs(spots[0].Y - spots[1].Y) >= 13;
        var apartHorizontally = Math.Abs(spots[0].X - spots[1].X) >= 30 * 13 * 0.55;
        Assert.True(apartVertically || apartHorizontally, $"{spots[0]} and {spots[1]} overlap");
    }

    [Fact]
    public void Labels_far_apart_both_keep_the_usual_place()
    {
        var spots = LabelPlacer.Place([new Point2D(0, 0), new Point2D(0, 500)], [10, 10], fontSize: 10, gap: 5);

        Assert.All(spots, spot => Assert.Equal(5, spot.X, 6));
    }
}
