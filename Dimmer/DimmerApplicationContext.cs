namespace Dimmer;

internal sealed class DimmerApplicationContext : ApplicationContext
{
    private readonly AppSettings _settings;
    private readonly OverlayManager _overlayManager;
    private readonly SettingsWindow _settingsWindow;
    private readonly NotifyIcon _trayIcon;

    public DimmerApplicationContext()
    {
        _settings = AppSettings.Load();
        _overlayManager = new OverlayManager(_settings);
        _settingsWindow = new SettingsWindow(_settings, _overlayManager);
        _trayIcon = BuildTrayIcon();
        _trayIcon.Visible = true;
        _settingsWindow.BringUp();
    }

    private NotifyIcon BuildTrayIcon()
    {
        var menu = new ContextMenuStrip
        {
            BackColor = Theme.Surface,
            ForeColor = Theme.Text,
            Renderer = new ToolStripProfessionalRenderer(new DarkMenuColors())
        };

        menu.Items.Add(MenuItem("Open controls", (_, _) => _settingsWindow.BringUp()));
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(MenuItem("Off", (_, _) => ApplyPreset(0)));
        menu.Items.Add(MenuItem("Dim 25%", (_, _) => ApplyPreset(25)));
        menu.Items.Add(MenuItem("Dim 50%", (_, _) => ApplyPreset(50)));
        menu.Items.Add(MenuItem("Dim 70%", (_, _) => ApplyPreset(70)));
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(MenuItem("Refresh displays", (_, _) =>
        {
            _overlayManager.Rebuild();
            _settingsWindow.BringUp();
        }));
        menu.Items.Add(MenuItem("Exit", (_, _) => ExitThread()));

        var icon = new NotifyIcon
        {
            Text = "Soft Dimmer",
            Icon = CreateTrayIcon(),
            ContextMenuStrip = menu
        };
        icon.DoubleClick += (_, _) => _settingsWindow.BringUp();
        return icon;
    }

    private static ToolStripMenuItem MenuItem(string text, EventHandler click)
    {
        var item = new ToolStripMenuItem(text);
        item.Click += click;
        return item;
    }

    private void ApplyPreset(int value)
    {
        _overlayManager.SetMasterDim(value);
        _settingsWindow.BringUp();
    }

    protected override void ExitThreadCore()
    {
        _trayIcon.Visible = false;
        _trayIcon.Dispose();
        _settingsWindow.Dispose();
        _overlayManager.Dispose();
        _settings.Save();
        base.ExitThreadCore();
    }

    private static Icon CreateTrayIcon()
    {
        using var bitmap = new Bitmap(32, 32);
        using var graphics = Graphics.FromImage(bitmap);
        graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        graphics.Clear(Color.Transparent);

        using var outer = new SolidBrush(Theme.Background);
        graphics.FillEllipse(outer, 2, 2, 28, 28);

        using var accent = new SolidBrush(Theme.Accent);
        graphics.FillPie(accent, 6, 5, 22, 22, 95, 210);

        using var cutout = new SolidBrush(Theme.Background);
        graphics.FillEllipse(cutout, 14, 4, 15, 22);

        using var border = new Pen(Color.White, 2);
        graphics.DrawEllipse(border, 3, 3, 26, 26);

        return Icon.FromHandle(bitmap.GetHicon());
    }

    private sealed class DarkMenuColors : ProfessionalColorTable
    {
        public override Color MenuItemSelected => Theme.SurfaceLight;
        public override Color MenuItemBorder => Theme.Accent;
        public override Color ToolStripDropDownBackground => Theme.Surface;
        public override Color ImageMarginGradientBegin => Theme.Surface;
        public override Color ImageMarginGradientMiddle => Theme.Surface;
        public override Color ImageMarginGradientEnd => Theme.Surface;
        public override Color SeparatorDark => Theme.Border;
        public override Color SeparatorLight => Theme.Border;
    }
}
