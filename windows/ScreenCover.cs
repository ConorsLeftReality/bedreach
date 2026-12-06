using Microsoft.Win32;

namespace BedReach;

/// <summary>
/// "Second screen off" on Windows: a plain black, always-on-top window over every screen
/// except the main one. Unlike disconnecting the display, nothing moves around, video keeps
/// playing on the main screen, and switching back on is instant. Double-click a black
/// screen to bring it back by hand.
/// </summary>
internal sealed class ScreenCover
{
    private readonly Control _ui;                  // created on the UI thread; used to marshal calls
    private readonly List<Form> _covers = [];

    public ScreenCover()
    {
        _ui = new Control();
        _ui.CreateControl();
        _ = _ui.Handle;
        // Screens plugged in / unplugged / rearranged: redraw the covers in the new places.
        SystemEvents.DisplaySettingsChanged += (_, _) => _ui.BeginInvoke(() => { if (_covers.Count > 0) { Hide(); Show(); } });
    }

    public string Apply(string action) => (string)_ui.Invoke(() =>
    {
        bool hasSecond = Screen.AllScreens.Length > 1;
        bool covered = _covers.Count > 0;
        bool want = action switch { "on" => false, "off" => true, "toggle" => !covered, _ => covered };
        if (want && !covered && hasSecond) Show();
        else if (!want && covered) Hide();
        if (!hasSecond && _covers.Count == 0) return ScreenState.None;
        return _covers.Count > 0 ? ScreenState.Off : ScreenState.On;
    });

    private void Show()
    {
        foreach (var s in Screen.AllScreens)
        {
            if (s.Primary) continue;
            var f = new Form
            {
                FormBorderStyle = FormBorderStyle.None,
                StartPosition = FormStartPosition.Manual,
                Bounds = s.Bounds,
                BackColor = Color.Black,
                TopMost = true,
                ShowInTaskbar = false,
                Text = "BedReach screen off",
            };
            f.DoubleClick += (_, _) => Hide();
            f.Show();
            f.Bounds = s.Bounds; // re-apply after show: Windows can nudge it on mixed-DPI setups
            _covers.Add(f);
        }
    }

    private void Hide()
    {
        foreach (var f in _covers) f.Close();
        _covers.Clear();
    }
}
