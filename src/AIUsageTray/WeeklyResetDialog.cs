namespace AIUsageTray;

internal sealed class WeeklyResetDialog : Form
{
    private readonly ComboBox day = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly DateTimePicker time = new() { Format = DateTimePickerFormat.Time, ShowUpDown = true };
    internal AppSettings Result { get; private set; }

    internal WeeklyResetDialog(AppSettings current)
    {
        Result = current;
        Text = "Claude weekly reset fallback";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterScreen;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        ClientSize = new Size(390, 190);
        Font = new Font("Segoe UI", 9f);

        var explanation = new Label
        {
            Text = "Claude Desktop does not always save weekly reset timestamps.\n" +
                   "Optionally enter the time shown in Claude's Usage screen.",
            AutoSize = false,
            Location = new Point(18, 15),
            Size = new Size(355, 45)
        };
        day.Items.Add("Learn automatically (recommended)");
        foreach (DayOfWeek value in Enum.GetValues<DayOfWeek>()) day.Items.Add(value);
        day.Location = new Point(18, 83); day.Size = new Size(215, 28);
        day.SelectedIndex = current.ClaudeWeeklyResetDay is null ? 0 : (int)current.ClaudeWeeklyResetDay.Value + 1;
        time.Location = new Point(247, 83); time.Size = new Size(125, 28);
        DateTime baseDate = DateTime.Today.Add(current.ClaudeWeeklyResetTime ?? new TimeSpan(21, 59, 0));
        time.Value = baseDate;
        time.Enabled = day.SelectedIndex > 0;
        day.SelectedIndexChanged += (_, _) => time.Enabled = day.SelectedIndex > 0;

        var save = new Button { Text = "Save", DialogResult = DialogResult.OK, Location = new Point(216, 137), Size = new Size(75, 30) };
        var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Location = new Point(297, 137), Size = new Size(75, 30) };
        save.Click += (_, _) =>
        {
            Result = day.SelectedIndex == 0
                ? current with { ClaudeWeeklyResetDay = null, ClaudeWeeklyResetTime = null }
                : current with
                {
                    ClaudeWeeklyResetDay = (DayOfWeek)(day.SelectedIndex - 1),
                    ClaudeWeeklyResetTime = time.Value.TimeOfDay
                };
        };
        AcceptButton = save; CancelButton = cancel;
        Controls.AddRange([explanation, day, time, save, cancel]);
    }
}
