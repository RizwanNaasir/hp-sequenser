namespace SequencerLighting.App;

/// <summary>Scales sizes written for 100% (96 DPI) to the screen's scaling, e.g. 2.5x at 250%.</summary>
internal static class Dpi
{
    private static readonly float Factor = GetFactor();

    public static int Px(int logical) => (int)Math.Round(logical * Factor);

    public static Size Px(int width, int height) => new(Px(width), Px(height));

    public static Padding Px(int left, int top, int right, int bottom) => new(Px(left), Px(top), Px(right), Px(bottom));

    private static float GetFactor()
    {
        using var g = Graphics.FromHwnd(IntPtr.Zero);
        return g.DpiX / 96f;
    }
}
