namespace Dimmer;

internal sealed class SettingsWindow : Form
{
    private readonly AppSettings _settings;
    private readonly OverlayManager _overlayManager;
    private readonly DimmerSlider _masterSlider = new();
    private readonly Label _masterValue = new();
    private readonly ToggleSwitch _linkToggle = new();
    private readonly FlowLayoutPanel _monitorList = new();
    private readonly List<(DimmerSlider Slider, Label ValueLabel, Screen Screen)> _screenRows = new();
    private bool _loading;

    public SettingsWindow(AppSettings settings, OverlayManager overlayManager)
    {
        _settings = settings;
        _overlayManager = overlayManager;
        _overlayManager.DisplaysChanged += (_, _) => BeginInvoke(RebuildMonitorRows);

        Text = "Soft Dimmer";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(760, 540);
        Size = new Size(860, 620);
        BackColor = Theme.Background;
        ForeColor = Theme.Text;
        Font = Theme.BodyFont;
        TopMost = true;
        DoubleBuffered = true;

        BuildLayout();
        LoadState();
    }

    public void BringUp()
    {
        if (!Visible)
        {
            Show();
        }

        LoadState();
        TopMost = true;
        WindowState = FormWindowState.Normal;
        Activate();
        BringToFront();
    }

    private void BuildLayout()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Padding = new Padding(18),
            BackColor = Theme.Background
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 178));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        Controls.Add(root);

        root.Controls.Add(BuildNavigation(), 0, 0);
        root.Controls.Add(BuildMainPanel(), 1, 0);
    }

    private Control BuildNavigation()
    {
        var nav = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Theme.Background,
            Padding = new Padding(0, 6, 14, 0)
        };

        var title = new Label
        {
            Text = "Soft Dimmer",
            AutoSize = false,
            Height = 42,
            Dock = DockStyle.Top,
            Font = Theme.TitleFont,
            ForeColor = Theme.Text
        };
        nav.Controls.Add(title);

        var screens = new ModernButton
        {
            Text = "Screens",
            IconGlyph = "\uE7F4",
            Accent = true,
            Dock = DockStyle.Top,
            Height = 42
        };
        nav.Controls.Add(screens);

        var spacer = new Panel { Height = 12, Dock = DockStyle.Top };
        nav.Controls.Add(spacer);

        var off = PresetButton("Turn off", "\uE7E8", 0);
        var dim25 = PresetButton("Dim 25%", "\uE706", 25);
        var dim50 = PresetButton("Dim 50%", "\uE708", 50);
        var dim70 = PresetButton("Dim 70%", "\uE709", 70);

        nav.Controls.Add(dim70);
        nav.Controls.Add(dim50);
        nav.Controls.Add(dim25);
        nav.Controls.Add(off);

        return nav;
    }

    private ModernButton PresetButton(string text, string icon, int value)
    {
        var button = new ModernButton
        {
            Text = text,
            IconGlyph = icon,
            Dock = DockStyle.Top,
            Height = 38,
            Margin = new Padding(0, 0, 0, 8)
        };
        button.Click += (_, _) => SetMaster(value);
        return button;
    }

    private Control BuildMainPanel()
    {
        var main = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4,
            BackColor = Theme.Background
        };
        main.RowStyles.Add(new RowStyle(SizeType.Absolute, 76));
        main.RowStyles.Add(new RowStyle(SizeType.Absolute, 134));
        main.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));
        main.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        main.Controls.Add(BuildHeader(), 0, 0);
        main.Controls.Add(BuildMasterPanel(), 0, 1);
        main.Controls.Add(BuildMonitorHeader(), 0, 2);
        main.Controls.Add(BuildMonitorList(), 0, 3);
        return main;
    }

    private Control BuildHeader()
    {
        var header = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            BackColor = Theme.Background
        };
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 124));

        var copy = new Label
        {
            Text = "Adjust monitor dimming with a click-through overlay.",
            Font = Theme.SectionFont,
            ForeColor = Theme.Text,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft
        };
        header.Controls.Add(copy, 0, 0);

        var refresh = new ModernButton
        {
            Text = "Refresh",
            IconGlyph = "\uE72C",
            Dock = DockStyle.Right,
            Width = 116
        };
        refresh.Click += (_, _) =>
        {
            _overlayManager.Rebuild();
            RebuildMonitorRows();
        };
        header.Controls.Add(refresh, 1, 0);
        return header;
    }

    private Control BuildMasterPanel()
    {
        var panel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Theme.Surface,
            Padding = new Padding(20, 16, 20, 16)
        };
        panel.Paint += (_, e) => DrawPanelBorder(e.Graphics, panel.ClientRectangle);

        var title = new Label
        {
            Text = "Master dim",
            Font = Theme.SectionFont,
            ForeColor = Theme.Text,
            Location = new Point(20, 14),
            Size = new Size(180, 26)
        };
        panel.Controls.Add(title);

        _masterValue.Font = new Font("Segoe UI", 20F, FontStyle.Bold);
        _masterValue.ForeColor = Theme.Accent;
        _masterValue.TextAlign = ContentAlignment.MiddleRight;
        _masterValue.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _masterValue.Location = new Point(panel.Width - 128, 10);
        _masterValue.Size = new Size(108, 42);
        panel.Controls.Add(_masterValue);
        panel.Resize += (_, _) => _masterValue.Left = panel.Width - 128;

        _masterSlider.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top;
        _masterSlider.Location = new Point(14, 58);
        _masterSlider.Width = panel.Width - 28;
        _masterSlider.ValueChanged += (_, _) =>
        {
            if (_loading)
            {
                return;
            }

            SetMaster(_masterSlider.Value);
        };
        panel.Resize += (_, _) => _masterSlider.Width = panel.Width - 28;
        panel.Controls.Add(_masterSlider);

        return panel;
    }

    private Control BuildMonitorHeader()
    {
        var header = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            BackColor = Theme.Background
        };
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 132));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 60));

        var title = new Label
        {
            Text = "Detected displays",
            Font = Theme.SectionFont,
            ForeColor = Theme.Text,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft
        };
        header.Controls.Add(title, 0, 0);

        var linked = new Label
        {
            Text = "Link sliders",
            Font = Theme.BodyFont,
            ForeColor = Theme.MutedText,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleRight
        };
        header.Controls.Add(linked, 1, 0);

        _linkToggle.Anchor = AnchorStyles.Right;
        _linkToggle.CheckedChanged += (_, _) =>
        {
            if (_loading)
            {
                return;
            }

            _overlayManager.SetLinkScreens(_linkToggle.Checked);
            RebuildMonitorRows();
        };
        header.Controls.Add(_linkToggle, 2, 0);

        return header;
    }

    private Control BuildMonitorList()
    {
        _monitorList.Dock = DockStyle.Fill;
        _monitorList.FlowDirection = FlowDirection.TopDown;
        _monitorList.WrapContents = false;
        _monitorList.AutoScroll = true;
        _monitorList.BackColor = Theme.Background;
        RebuildMonitorRows();
        return _monitorList;
    }

    private void LoadState()
    {
        _loading = true;
        _linkToggle.Checked = _settings.LinkScreens;
        _masterSlider.Value = _settings.MasterDim;
        _masterValue.Text = $"{_settings.MasterDim}%";
        foreach (var row in _screenRows)
        {
            row.Slider.Value = _overlayManager.GetDim(row.Screen);
            row.ValueLabel.Text = $"{row.Slider.Value}%";
        }

        _loading = false;
    }

    private void SetMaster(int value)
    {
        _loading = true;
        _masterSlider.Value = value;
        _masterValue.Text = $"{value}%";
        _loading = false;

        _overlayManager.SetMasterDim(value);
        foreach (var row in _screenRows)
        {
            row.Slider.Value = _overlayManager.GetDim(row.Screen);
            row.ValueLabel.Text = $"{row.Slider.Value}%";
        }
    }

    private void RebuildMonitorRows()
    {
        if (IsDisposed)
        {
            return;
        }

        _screenRows.Clear();
        _monitorList.SuspendLayout();
        _monitorList.Controls.Clear();

        var screens = Screen.AllScreens;
        for (var i = 0; i < screens.Length; i++)
        {
            _monitorList.Controls.Add(BuildMonitorRow(i + 1, screens[i]));
        }

        _monitorList.ResumeLayout();
        LoadState();
    }

    private Control BuildMonitorRow(int number, Screen screen)
    {
        var row = new Panel
        {
            Width = Math.Max(560, _monitorList.ClientSize.Width - 24),
            Height = 98,
            BackColor = Theme.Surface,
            Margin = new Padding(0, 0, 0, 12),
            Padding = new Padding(16)
        };
        row.Paint += (_, e) => DrawPanelBorder(e.Graphics, row.ClientRectangle);
        _monitorList.Resize += (_, _) => row.Width = Math.Max(560, _monitorList.ClientSize.Width - 24);

        var icon = new Label
        {
            Text = "\uE7F4",
            Font = new Font("Segoe MDL2 Assets", 22F),
            ForeColor = Theme.Accent2,
            Location = new Point(16, 17),
            Size = new Size(42, 44),
            TextAlign = ContentAlignment.MiddleCenter
        };
        row.Controls.Add(icon);

        var name = new Label
        {
            Text = $"Display {number}",
            Font = Theme.SectionFont,
            ForeColor = Theme.Text,
            Location = new Point(68, 14),
            Size = new Size(170, 24)
        };
        row.Controls.Add(name);

        var bounds = screen.Bounds;
        var details = new Label
        {
            Text = $"{bounds.Width} x {bounds.Height} at {bounds.X}, {bounds.Y}",
            Font = Theme.SmallFont,
            ForeColor = Theme.MutedText,
            Location = new Point(68, 42),
            Size = new Size(260, 22)
        };
        row.Controls.Add(details);

        var value = new Label
        {
            Font = Theme.SectionFont,
            ForeColor = Theme.Accent,
            TextAlign = ContentAlignment.MiddleRight,
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            Location = new Point(row.Width - 78, 17),
            Size = new Size(54, 24)
        };
        row.Controls.Add(value);

        var slider = new DimmerSlider
        {
            Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top,
            Location = new Point(332, 44),
            Width = row.Width - 356,
            Enabled = !_settings.LinkScreens
        };
        row.Controls.Add(slider);
        row.Resize += (_, _) =>
        {
            value.Left = row.Width - 78;
            slider.Width = row.Width - 356;
        };

        slider.ValueChanged += (_, _) =>
        {
            value.Text = $"{slider.Value}%";
            if (_loading || _settings.LinkScreens)
            {
                return;
            }

            _overlayManager.SetMonitorDim(screen.DeviceName, slider.Value);
        };

        _screenRows.Add((slider, value, screen));
        return row;
    }

    private static void DrawPanelBorder(Graphics graphics, Rectangle bounds)
    {
        graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        bounds.Width -= 1;
        bounds.Height -= 1;
        using var path = Theme.Rounded(bounds, 8);
        using var border = new Pen(Theme.Border);
        graphics.DrawPath(border, path);
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (e.CloseReason == CloseReason.UserClosing)
        {
            e.Cancel = true;
            Hide();
            return;
        }

        base.OnFormClosing(e);
    }
}
