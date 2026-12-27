using System;
using System.Linq;
using System.Windows.Media.Animation;
using Directory = System.IO.Directory;
using File = System.IO.File;

static class MotionTests
{
    static int? Frames(double framesPerSecond)
    {
        return Timeline.GetDesiredFrameRate(Motion.Frugal(new DoubleAnimation(0, 1, TimeSpan.FromSeconds(1)), framesPerSecond));
    }

    [Case("motion: an animation draws as few frames as it asks for, and never more than the limit")]
    static void FewFrames()
    {
        Check.Equal(Motion.MostFramesPerSecond, Timeline.GetDesiredFrameRate(Motion.Frugal(new DoubleAnimation())));
        Check.Equal(2, Frames(1.3));
        Check.Equal(Motion.MostFramesPerSecond, Frames(77));
    }

    [Case("motion: every endless animation is frugal, or it takes over 10% of a core for as long as it shows")]
    static void EndlessOnesAreFrugal()
    {
        var endless = Directory.GetFiles("src", "*.cs").SelectMany(File.ReadAllLines).Where(line => line.Contains("RepeatBehavior.Forever")).ToList();
        Check.True(endless.Count > 0, "endless animations found");
        foreach (var line in endless) Check.True(line.Contains("Motion.Frugal("), line.Trim());
    }
}
