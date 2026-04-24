using Microsoft.Win32;

namespace Dimmer;

internal sealed class OverlayManager : IDisposable
{
    private readonly AppSettings _settings;
    private readonly Dictionary<string, OverlayWindow> _overlays = new();

    public event EventHandler? DisplaysChanged;

    public OverlayManager(AppSettings settings)
    {
        _settings = settings;
        SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;
        Rebuild();
    }

    public IReadOnlyList<Screen> Screens => Screen.AllScreens;

    public void Rebuild()
    {
        var screens = Screen.AllScreens;
        var liveKeys = screens.Select(screen => screen.DeviceName).ToHashSet();

        foreach (var stale in _overlays.Keys.Where(key => !liveKeys.Contains(key)).ToList())
        {
            _overlays[stale].Close();
            _overlays[stale].Dispose();
            _overlays.Remove(stale);
        }

        foreach (var screen in screens)
        {
            if (_overlays.TryGetValue(screen.DeviceName, out var existing))
            {
                existing.MoveTo(screen);
                continue;
            }

            var overlay = new OverlayWindow(screen);
            _overlays[screen.DeviceName] = overlay;
            overlay.Show();
        }

        ApplySettings();
    }

    public int GetDim(Screen screen)
    {
        if (_settings.LinkScreens)
        {
            return _settings.MasterDim;
        }

        return _settings.MonitorDims.TryGetValue(screen.DeviceName, out var dim)
            ? dim
            : _settings.MasterDim;
    }

    public void SetMasterDim(int value)
    {
        _settings.MasterDim = Math.Clamp(value, 0, 95);
        foreach (var screen in Screen.AllScreens)
        {
            _settings.MonitorDims[screen.DeviceName] = _settings.MasterDim;
        }

        ApplySettings();
        _settings.Save();
    }

    public void SetMonitorDim(string screenKey, int value)
    {
        _settings.MonitorDims[screenKey] = Math.Clamp(value, 0, 95);
        ApplySettings();
        _settings.Save();
    }

    public void SetLinkScreens(bool enabled)
    {
        _settings.LinkScreens = enabled;
        if (enabled)
        {
            foreach (var screen in Screen.AllScreens)
            {
                _settings.MonitorDims[screen.DeviceName] = _settings.MasterDim;
            }
        }

        ApplySettings();
        _settings.Save();
    }

    public void ApplySettings()
    {
        foreach (var screen in Screen.AllScreens)
        {
            if (_overlays.TryGetValue(screen.DeviceName, out var overlay))
            {
                overlay.ApplyDim(GetDim(screen));
            }
        }
    }

    private void OnDisplaySettingsChanged(object? sender, EventArgs e)
    {
        Rebuild();
        DisplaysChanged?.Invoke(this, EventArgs.Empty);
    }

    public void Dispose()
    {
        SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;
        foreach (var overlay in _overlays.Values)
        {
            overlay.Close();
            overlay.Dispose();
        }

        _overlays.Clear();
    }
}
