namespace Mascot.App;

/// <summary>
/// Edits a list of <see cref="EventLine"/> entries (enabled / text / voice), one row per
/// entry, with add / remove buttons. Used by the Settings dialog for start/click/drag lines.
/// </summary>
public sealed class EventLineEditor : FlowLayoutPanel
{
    private const int MaxEntries = 8;

    public EventLineEditor(IEnumerable<EventLine> initial)
    {
        FlowDirection = FlowDirection.TopDown;
        WrapContents = false;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;

        foreach (EventLine line in initial)
        {
            AddRow(line);
        }

        var add = new Button { Text = "+ Add line", Width = 90, AutoSize = false };
        add.Click += (_, _) => AddRow(new EventLine());
        Controls.Add(add);
    }

    /// <summary>Current entries in row order.</summary>
    public IReadOnlyList<EventLine> Lines => ReadRows();

    public int Count => Controls.Count - 1; // minus the add button

    /// <summary>Removes all entries (keeps the add button).</summary>
    public void ClearEntries()
    {
        while (Count > 0)
        {
            RemoveRow(0);
        }
    }

    public EventLine GetLine(int index) => ReadRows()[index];

    public void AddEmptyLine() => AddRow(new EventLine());

    public void RemoveRow(int index)
    {
        if (index < 0 || index >= Count)
        {
            return;
        }

        // Rows are the first Count controls; the add button is last.
        Control row = Controls[index];
        Controls.Remove(row);
        row.Dispose();
    }

    private void AddRow(EventLine line)
    {
        if (Count >= MaxEntries)
        {
            return;
        }

        var row = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
        };

        var enabled = new CheckBox { Checked = line.Enabled, AutoSize = true, Padding = new Padding(0, 4, 0, 0) };
        var text = new TextBox { Width = 150, Text = line.Text ?? string.Empty, PlaceholderText = "text" };
        var voice = new TextBox { Width = 110, Text = line.Voice ?? string.Empty, PlaceholderText = "*.wav / *.mp3" };
        var browse = new Button { Text = "…", Width = 26, Height = 23 };
        browse.Click += (_, _) =>
        {
            using var dialog = new OpenFileDialog
            {
                Title = "Choose a voice file",
                Filter = "Voice files (*.wav;*.mp3)|*.wav;*.mp3|All files (*.*)|*.*",
                CheckFileExists = true,
            };
            if (dialog.ShowDialog() == DialogResult.OK)
            {
                voice.Text = dialog.FileName;
            }
        };
        var remove = new Button { Text = "×", Width = 26, Height = 23 };
        remove.Click += (_, _) =>
        {
            int index = Controls.IndexOf(row);
            RemoveRow(index);
        };

        row.Controls.Add(enabled);
        row.Controls.Add(text);
        row.Controls.Add(voice);
        row.Controls.Add(browse);
        row.Controls.Add(remove);
        Controls.Add(row);
    }

    private List<EventLine> ReadRows()
    {
        var lines = new List<EventLine>(Count);
        for (int i = 0; i < Count; i++)
        {
            FlowLayoutPanel row = (FlowLayoutPanel)Controls[i];
            var enabled = (CheckBox)row.Controls[0];
            var text = (TextBox)row.Controls[1];
            var voice = (TextBox)row.Controls[2];
            lines.Add(new EventLine
            {
                Enabled = enabled.Checked,
                Text = NullIfBlank(text.Text),
                Voice = NullIfBlank(voice.Text),
            });
        }

        return lines;
    }

    private static string? NullIfBlank(string value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
