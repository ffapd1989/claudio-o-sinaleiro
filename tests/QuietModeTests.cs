static class QuietModeTests
{
    [Case("full screen, a full-screen game and presentation mode are quiet; the rest is not")]
    static void States()
    {
        foreach (var quiet in new[] { 2, 3, 4 }) Check.True(QuietMode.IsQuiet(quiet), "state " + quiet);
        foreach (var open in new[] { 1, 5, 6, 7, 0 }) Check.True(!QuietMode.IsQuiet(open), "state " + open);
    }
}
