using System.Drawing.Drawing2D;

namespace Dimmer;

internal static class Theme
{
    public static readonly Color Background = Color.FromArgb(19, 22, 27);
    public static readonly Color Surface = Color.FromArgb(30, 34, 41);
    public static readonly Color SurfaceLight = Color.FromArgb(40, 45, 54);
    public static readonly Color Border = Color.FromArgb(58, 65, 77);
    public static readonly Color Text = Color.FromArgb(242, 245, 248);
    public static readonly Color MutedText = Color.FromArgb(154, 164, 178);
    public static readonly Color Accent = Color.FromArgb(82, 179, 255);
    public static readonly Color Accent2 = Color.FromArgb(84, 214, 169);
    public static readonly Color Warning = Color.FromArgb(255, 191, 105);

    public static readonly Font TitleFont = new("Segoe UI", 18F, FontStyle.Bold);
    public static readonly Font SectionFont = new("Segoe UI", 11F, FontStyle.Bold);
    public static readonly Font BodyFont = new("Segoe UI", 9.5F, FontStyle.Regular);
    public static readonly Font SmallFont = new("Segoe UI", 8.75F, FontStyle.Regular);
    public static readonly Font IconFont = new("Segoe MDL2 Assets", 12F, FontStyle.Regular);

    public static GraphicsPath Rounded(Rectangle bounds, int radius)
    {
        var path = new GraphicsPath();
        radius = Math.Max(1, Math.Min(radius, Math.Min(bounds.Width, bounds.Height) / 2));
        var diameter = radius * 2;
        var arc = new Rectangle(bounds.Location, new Size(diameter, diameter));

        path.AddArc(arc, 180, 90);
        arc.X = bounds.Right - diameter;
        path.AddArc(arc, 270, 90);
        arc.Y = bounds.Bottom - diameter;
        path.AddArc(arc, 0, 90);
        arc.X = bounds.Left;
        path.AddArc(arc, 90, 90);
        path.CloseFigure();
        return path;
    }
}
