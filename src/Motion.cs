using System;
using System.Windows.Media.Animation;

public static class Motion
{
    public const int MostFramesPerSecond = 20;

    public static DoubleAnimation Frugal(DoubleAnimation animation, double framesPerSecond = MostFramesPerSecond)
    {
        Timeline.SetDesiredFrameRate(animation, (int)Math.Ceiling(Math.Min(MostFramesPerSecond, framesPerSecond)));
        return animation;
    }
}
