using System.Drawing.Drawing2D;
using System.Globalization;
using System.Runtime.InteropServices;

namespace AIUsageTray;

internal enum UsageProvider { Claude, Codex }

internal static class TrayIconRenderer
{
    [DllImport("user32.dll", CharSet = CharSet.Auto)] private static extern bool DestroyIcon(IntPtr handle);

    internal static Icon Create(double? percent, ProviderState state, UsageProvider provider)
    {
        using var bitmap = new Bitmap(64, 64);
        using Graphics g = Graphics.FromImage(bitmap);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        Color normal = provider == UsageProvider.Claude
            ? Color.FromArgb(97, 200, 145)
            : Color.FromArgb(95, 157, 255);
        Color accent = state is ProviderState.Error or ProviderState.Waiting or ProviderState.NotDetected ||
                       state == ProviderState.Stale || percent is null ? Color.FromArgb(122, 128, 140)
            : percent >= 85 ? Color.FromArgb(239, 93, 88)
            : percent >= 65 ? Color.FromArgb(242, 170, 71)
            : normal;
        Color background = provider == UsageProvider.Claude
            ? Color.FromArgb(30, 31, 36)
            : Color.FromArgb(24, 29, 39);
        Color trackColor = provider == UsageProvider.Claude
            ? Color.FromArgb(76, 79, 88)
            : Color.FromArgb(67, 76, 93);
        using var fill = new SolidBrush(background);
        using var track = new Pen(trackColor, 5) { StartCap = LineCap.Square, EndCap = LineCap.Square };
        using var progress = new Pen(accent, 5) { StartCap = LineCap.Square, EndCap = LineCap.Square };
        g.FillRectangle(fill, 0, 0, 64, 64);
        DrawSquareProgress(g, track, 100);
        DrawSquareProgress(g, progress, percent is null || state is ProviderState.Error or
            ProviderState.Waiting or ProviderState.NotDetected ? 0 : Math.Clamp(percent.Value, 0, 100));
        string text = state == ProviderState.Error ? "!"
            : percent is null ? "–" : Math.Round(percent.Value).ToString("0", CultureInfo.InvariantCulture);
        float fontSize = text.Length >= 3 ? 25 : text.Length == 2 ? 34 : 41;
        using var font = new Font("Arial Narrow", fontSize, FontStyle.Bold, GraphicsUnit.Pixel);
        using var brush = new SolidBrush(Color.White);
        SizeF size = g.MeasureString(text, font);
        g.DrawString(text, font, brush, (64 - size.Width) / 2f, (64 - size.Height) / 2f - 3);
        IntPtr handle = bitmap.GetHicon();
        try { using Icon temporary = Icon.FromHandle(handle); return (Icon)temporary.Clone(); }
        finally { DestroyIcon(handle); }
    }

    private static void DrawSquareProgress(Graphics g, Pen pen, double percent)
    {
        const float left = 3, top = 3, right = 60, bottom = 60;
        PointF[] points = [new(31.5f, top), new(right, top), new(right, bottom),
            new(left, bottom), new(left, top), new(31.5f, top)];
        float total = 2 * (right - left) + 2 * (bottom - top);
        float remaining = total * (float)(percent / 100d);
        for (int i = 0; i < points.Length - 1 && remaining > 0; i++)
        {
            PointF from = points[i], to = points[i + 1];
            float length = MathF.Sqrt(MathF.Pow(to.X - from.X, 2) + MathF.Pow(to.Y - from.Y, 2));
            if (remaining >= length)
            {
                g.DrawLine(pen, from, to);
                remaining -= length;
            }
            else
            {
                float ratio = remaining / length;
                g.DrawLine(pen, from, new PointF(from.X + (to.X - from.X) * ratio,
                    from.Y + (to.Y - from.Y) * ratio));
                remaining = 0;
            }
        }
    }
}
