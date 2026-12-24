using System.Drawing;
using Forms = System.Windows.Forms;
using WpfApplication = System.Windows.Application;

namespace ChatGptUsageTray;

public sealed class TrayController : IDisposable
{
    private readonly MainWindow _window;
    private readonly Forms.NotifyIcon _icon;
    private readonly IUsageProvider _provider = new DemoUsageProvider();
    private UsagePeriod _period = UsagePeriod.FiveHours;
    private bool _disposed;

    public TrayController(MainWindow window)
    {
        _window = window;
        _icon = new Forms.NotifyIcon
        {
            Icon = SystemIcons.Information,
            Visible = true,
            Text = "ChatGPT 사용량"
        };
        _icon.MouseClick += (_, e) => { if (e.Button == Forms.MouseButtons.Left) _ = _window.RefreshAsync(); };
        BuildMenu();
        _ = _window.RefreshAsync();
    }

    private void BuildMenu()
    {
        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add("설정 창 열기", null, (_, _) => { _window.Show(); _window.Activate(); });
        menu.Items.Add(new Forms.ToolStripSeparator());
        AddPeriod(menu, "5시간", UsagePeriod.FiveHours);
        AddPeriod(menu, "1일", UsagePeriod.OneDay);
        AddPeriod(menu, "1주일", UsagePeriod.OneWeek);
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add("종료", null, (_, _) => _window.ExitApplication());
        _icon.ContextMenuStrip = menu;
    }

    private void AddPeriod(Forms.ContextMenuStrip menu, string label, UsagePeriod period)
    {
        var item = new Forms.ToolStripMenuItem(label) { CheckOnClick = true, Checked = period == _period };
        item.Click += async (_, _) =>
        {
            _period = period;
            foreach (Forms.ToolStripItem sibling in menu.Items)
                if (sibling is Forms.ToolStripMenuItem m && m.Text is "5시간" or "1일" or "1주일") m.Checked = m.Text == label;
            await _window.RefreshAsync();
        };
        menu.Items.Add(item);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _icon.Visible = false;
        _icon.Dispose();
    }
}
