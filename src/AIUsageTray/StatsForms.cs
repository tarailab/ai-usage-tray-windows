using System.Diagnostics;
using System.Drawing.Drawing2D;

namespace AIUsageTray;

internal abstract class StatsFormBase : Form
{
    private Point dragOrigin;
    private readonly bool overlay;
    private Rectangle CloseBounds => new(Width - 36, 7, 29, 29);
    private Rectangle AuthorBounds => new(Width - 220, 8, 72, 25);

    protected StatsFormBase(Size size, Color background, bool overlay)
    {
        this.overlay = overlay;
        Size = size;
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        BackColor = background;
        DoubleBuffered = true;
        Font = new Font("Segoe UI", 9f);
        StartPosition = FormStartPosition.Manual;
        MouseDown += (_, e) => { if (e.Button == MouseButtons.Left) dragOrigin = e.Location; };
        MouseMove += (_, e) =>
        {
            Cursor = overlay && AuthorBounds.Contains(e.Location) ? Cursors.Hand : Cursors.Default;
            if (overlay && e.Button == MouseButtons.Left && !AuthorBounds.Contains(e.Location))
                Location = new(Left + e.X - dragOrigin.X, Top + e.Y - dragOrigin.Y);
        };
        MouseUp += (_, e) =>
        {
            if (!overlay || e.Button != MouseButtons.Left) return;
            if (CloseBounds.Contains(e.Location)) Hide();
            else if (AuthorBounds.Contains(e.Location)) AppInstaller.OpenGitHub();
        };
        KeyDown += (_, e) => { if (e.KeyCode == Keys.Escape) Hide(); };
    }

    protected bool IsOverlay => overlay;
    protected override bool ShowWithoutActivation => !overlay;

    internal void ShowAt(Point location, bool activate)
    {
        Location = location;
        if (!Visible) Show();
        if (activate) Activate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using var border = new Pen(BorderColor);
        e.Graphics.DrawRectangle(border, 0, 0, Width - 1, Height - 1);
        DrawContent(e.Graphics, new Rectangle(18, 15, Width - 36, Height - 30));
        if (!overlay) return;
        using var closeFont = new Font("Segoe UI", 13f, FontStyle.Bold);
        using var closeBrush = new SolidBrush(Color.FromArgb(184, 190, 202));
        using var linkFont = new Font("Segoe UI Semibold", 8.5f, FontStyle.Underline);
        using var linkBrush = new SolidBrush(Color.FromArgb(137, 174, 235));
        e.Graphics.DrawString("@tarailab", linkFont, linkBrush, Width - 216, 12);
        e.Graphics.DrawString("×", closeFont, closeBrush, Width - 31, 8);
    }

    protected abstract Color BorderColor { get; }
    protected abstract void DrawContent(Graphics g, Rectangle area);
}

internal sealed class ClaudeStatsForm : StatsFormBase
{
    private ClaudeSnapshot snapshot = ClaudeSnapshot.Empty("Waiting for Claude data…");
    internal ClaudeStatsForm(bool overlay) : base(new Size(overlay ? 450 : 420, 244),
        Color.FromArgb(28, 29, 34), overlay)
    { Text = overlay ? "Claude Usage Overlay" : string.Empty; }
    protected override Color BorderColor => Color.FromArgb(63, 66, 75);

    internal void UpdateSnapshot(ClaudeSnapshot value)
    {
        snapshot = value;
        Height = Math.Max(180, 100 + Math.Min(4, Math.Max(1, snapshot.Metrics.Count)) * 48);
        Invalidate();
    }

    protected override void DrawContent(Graphics g, Rectangle area)
    {
        using var titleFont = new Font("Segoe UI Semibold", 12f);
        using var valueFont = new Font("Segoe UI Semibold", 9.5f);
        using var title = new SolidBrush(Color.FromArgb(242, 242, 245));
        using var text = new SolidBrush(Color.FromArgb(224, 226, 231));
        using var muted = new SolidBrush(Color.FromArgb(151, 155, 166));
        g.DrawString("CLAUDE USAGE", titleFont, title, area.Left, area.Top);
        g.DrawString("Ctrl+Alt+C", Font, muted, area.Right - (IsOverlay ? 104 : 72), area.Top + 3);
        if (snapshot.Metrics.Count == 0)
        {
            using var statusFont = new Font("Segoe UI Semibold", 10f);
            g.DrawString(snapshot.Status.Label, statusFont, text, area.Left, area.Top + 38);
            g.DrawString(snapshot.Status.Guidance, Font, muted,
                new RectangleF(area.Left, area.Top + 64, area.Width, 55));
        }
        else
        {
            int y = area.Top + 38;
            foreach (ClaudeMetric metric in snapshot.Metrics.Take(4))
            {
                g.DrawString(metric.Label, valueFont, text, area.Left, y);
                string value = metric.IsAvailable ? $"{metric.Utilization:0}% used  ·  {metric.Remaining:0}% left" : "not available locally";
                SizeF size = g.MeasureString(value, valueFont);
                g.DrawString(value, valueFont, metric.IsAvailable ? text : muted, area.Right - size.Width, y);
                int barY = y + 21;
                using var track = new SolidBrush(Color.FromArgb(57, 60, 68));
                Color accent = !metric.IsAvailable ? Color.FromArgb(92, 95, 105)
                    : metric.Utilization >= 85 ? Color.FromArgb(239, 93, 88)
                    : metric.Utilization >= 65 ? Color.FromArgb(242, 170, 71)
                    : Color.FromArgb(97, 200, 145);
                using var fill = new SolidBrush(accent);
                g.FillRoundedRectangle(track, new Rectangle(area.Left, barY, area.Width, 7), 3);
                int usedWidth = metric.IsAvailable ? (int)Math.Round(area.Width * metric.Utilization / 100d) : 0;
                if (usedWidth > 0) g.FillRoundedRectangle(fill,
                    new Rectangle(area.Left, barY, Math.Max(6, usedWidth), 7), 3);
                string reset = metric.ResetAt is null ? "Reset time: learning"
                    : metric.ResetIsFallback ? $"Reset {metric.ResetAt.Value.LocalDateTime:ddd h:mm tt} (your fallback)"
                    : $"Next reset ≈ {metric.ResetAt.Value.LocalDateTime:ddd h:mm tt}";
                if (!metric.IsAvailable && metric.ResetAt is null) reset = "Separate Fable value is not saved by Claude Desktop";
                g.DrawString(reset, new Font("Segoe UI", 8f), muted, area.Left, barY + 10);
                y += 48;
            }
        }
        DateTimeOffset? freshest = snapshot.Metrics.Where(x => x.IsAvailable).Select(x => (DateTimeOffset?)x.ObservedAt).Max();
        string footer = freshest is null ? $"{StateName(snapshot.Status.State)}  ·  checked {snapshot.CheckedAt.LocalDateTime:HH:mm:ss}"
            : $"{StateName(snapshot.Status.State)}  ·  data {TimeFormatting.Age(freshest.Value, snapshot.CheckedAt)}  ·  checked {snapshot.CheckedAt.LocalDateTime:HH:mm:ss}";
        g.DrawString(footer, new Font("Segoe UI", 8f), muted, area.Left, area.Bottom - 17);
    }

    private static string StateName(ProviderState state) => state switch
    {
        ProviderState.Ready => "Current",
        ProviderState.Stale => "Stale",
        ProviderState.Waiting => "Waiting",
        ProviderState.NotDetected => "Optional",
        _ => "Needs attention"
    };
}

internal sealed class CodexStatsForm : StatsFormBase
{
    private CodexSnapshot snapshot = CodexSnapshot.Empty("Waiting for Codex data…");
    internal CodexStatsForm(bool overlay) : base(new Size(overlay ? 450 : 420, 210),
        Color.FromArgb(25, 29, 38), overlay)
    { Text = overlay ? "Codex Usage Overlay" : string.Empty; }
    protected override Color BorderColor => Color.FromArgb(58, 70, 91);

    internal void UpdateSnapshot(CodexSnapshot value)
    {
        snapshot = value;
        Height = Math.Max(210, 148 + Math.Min(3, Math.Max(1, snapshot.Limits.Count)) * 48);
        Invalidate();
    }

    protected override void DrawContent(Graphics g, Rectangle area)
    {
        using var titleFont = new Font("Segoe UI Semibold", 12f);
        using var valueFont = new Font("Segoe UI Semibold", 9.5f);
        using var title = new SolidBrush(Color.FromArgb(242, 245, 250));
        using var text = new SolidBrush(Color.FromArgb(224, 230, 240));
        using var muted = new SolidBrush(Color.FromArgb(145, 155, 173));
        g.DrawString("CODEX USAGE", titleFont, title, area.Left, area.Top);
        g.DrawString("Ctrl+Alt+O", Font, muted, area.Right - (IsOverlay ? 104 : 72), area.Top + 3);
        if (snapshot.Limits.Count == 0)
        {
            using var statusFont = new Font("Segoe UI Semibold", 10f);
            g.DrawString(snapshot.Status.Label, statusFont, text, area.Left, area.Top + 38);
            g.DrawString(snapshot.Status.Guidance, Font, muted,
                new RectangleF(area.Left, area.Top + 64, area.Width, 52));
        }
        else
        {
            int y = area.Top + 38;
            foreach (CodexLimit limit in snapshot.Limits.Take(3))
            {
                g.DrawString(limit.Label, valueFont, text, area.Left, y);
                string value = $"{limit.UsedPercent:0}% used  ·  {limit.Remaining:0}% left";
                SizeF size = g.MeasureString(value, valueFont);
                g.DrawString(value, valueFont, text, area.Right - size.Width, y);
                int barY = y + 21;
                using var track = new SolidBrush(Color.FromArgb(54, 62, 77));
                Color accent = limit.UsedPercent >= 85 ? Color.FromArgb(239, 93, 88)
                    : limit.UsedPercent >= 65 ? Color.FromArgb(242, 170, 71) : Color.FromArgb(95, 157, 255);
                using var fill = new SolidBrush(accent);
                g.FillRoundedRectangle(track, new Rectangle(area.Left, barY, area.Width, 7), 3);
                int usedWidth = (int)Math.Round(area.Width * limit.UsedPercent / 100d);
                if (usedWidth > 0) g.FillRoundedRectangle(fill,
                    new Rectangle(area.Left, barY, Math.Max(6, usedWidth), 7), 3);
                string reset = limit.ResetsAt is null ? "Reset time not reported"
                    : $"Resets {limit.ResetsAt.Value.LocalDateTime:ddd h:mm tt}";
                g.DrawString(reset, new Font("Segoe UI", 8f), muted, area.Left, barY + 10);
                y += 48;
            }
        }
        int tokenY = area.Bottom - 58;
        using var tokenFont = new Font("Segoe UI Semibold", 9f);
        g.DrawString($"Task tokens  {TimeFormatting.Number(snapshot.TotalTokens)}     Latest turn  {TimeFormatting.Number(snapshot.LastTurnTokens)}",
            tokenFont, text, area.Left, tokenY);
        string context = snapshot.ContextWindow is null ? $"Plan {snapshot.PlanType ?? "unknown"}"
            : $"Model context window  {TimeFormatting.Number(snapshot.ContextWindow.Value)}  ·  plan {snapshot.PlanType ?? "unknown"}";
        g.DrawString(context, new Font("Segoe UI", 8f), muted, area.Left, tokenY + 20);
        string state = snapshot.Status.State switch
        {
            ProviderState.Ready => "Current",
            ProviderState.Stale => "Stale",
            ProviderState.Waiting => "Waiting",
            ProviderState.NotDetected => "Optional",
            _ => "Needs attention"
        };
        string footer = snapshot.ObservedAt is null ? $"{state}  ·  checked {snapshot.CheckedAt.LocalDateTime:HH:mm:ss}"
            : $"{state}  ·  data {TimeFormatting.Age(snapshot.ObservedAt.Value, snapshot.CheckedAt)}  ·  checked {snapshot.CheckedAt.LocalDateTime:HH:mm:ss}";
        g.DrawString(footer, new Font("Segoe UI", 8f), muted, area.Left, area.Bottom - 15);
    }
}
