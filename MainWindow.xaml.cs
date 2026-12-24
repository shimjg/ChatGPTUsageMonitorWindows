using System.ComponentModel;
using System.IO;
using System.Text.Json;
using System.Security.Cryptography;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace ChatGptUsageTray;

public partial class MainWindow : Window
{
    private readonly CodexUsageProvider _provider = new();
    private readonly Dictionary<string, bool> _shown = new() { ["usage5"] = true, ["used5"] = true, ["reset5"] = false, ["week"] = true, ["usedW"] = true, ["resetW"] = false };
    private bool _allowClose;
    private double _hue = 294;
    private double _backgroundOpacity = 1;
    private double _refreshMinutes = 5;
    private readonly System.Windows.Threading.DispatcherTimer _refreshTimer = new();
    private static readonly string SettingsPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CodexGauge", "settings.json");
    private string _apiKey = "";

    private sealed class SavedSettings
    {
        public Dictionary<string, bool> Shown { get; set; } = new();
        public double FontSize { get; set; } = 16;
        public double Hue { get; set; } = 294;
        public double BackgroundOpacity { get; set; } = 1;
        public double RefreshMinutes { get; set; } = 5;
        public string ApiKeyEncrypted { get; set; } = "";
        public double Left { get; set; } = double.NaN;
        public double Top { get; set; } = double.NaN;
    }

    public MainWindow()
    {
        InitializeComponent();
        LoadSettings();
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (!IsPositionVisible()) PositionAboveTaskbar();
        Topmost = true;
        Activate();
        Focus();
        _refreshTimer.Interval = TimeSpan.FromMinutes(_refreshMinutes);
        _refreshTimer.Tick += async (_, _) => await RefreshAsync();
        _refreshTimer.Start();
        await RefreshAsync();
    }

    private bool IsPositionVisible()
    {
        var area = SystemParameters.WorkArea;
        return !double.IsNaN(Left) && !double.IsNaN(Top) && Left + 40 >= area.Left && Top + 20 >= area.Top && Left <= area.Right - 40 && Top <= area.Bottom - 20;
    }

    private void PositionAboveTaskbar()
    {
        var area = SystemParameters.WorkArea;
        Left = area.Left + Math.Max(0, (area.Width - Width) / 2);
        Top = area.Top + Math.Max(0, (area.Height - Height) / 2);
    }

    private void Window_MouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (e.OriginalSource is System.Windows.Controls.Button) return;
        if (e.ChangedButton != System.Windows.Input.MouseButton.Left) return;
        try { DragMove(); SaveSettings(); } catch (InvalidOperationException) { }
    }

    public async Task RefreshAsync()
    {
        try
        {
        var allowed = new HashSet<string> { "usage5", "used5", "reset5", "week", "usedW", "resetW", "window5", "windowW", "plan", "limitName", "modelActual" };
        foreach (var key in _shown.Keys.Where(key => !allowed.Contains(key)).ToList()) _shown.Remove(key);
        var five = await _provider.GetAsync(UsagePeriod.FiveHours);
        var day = await _provider.GetAsync(UsagePeriod.OneDay);
        var week = await _provider.GetAsync(UsagePeriod.OneWeek);
        ConnectionStatus.Text = "Codex CLI 로그인됨 · 자동으로 불러옵니다";
        var parts = new List<string>();
        if (_shown["usage5"]) parts.Add($"5h {100 - (int)five.Percent}% left");
        if (_shown.TryGetValue("used5", out var u5) && u5) parts.Add($"5h used {(int)five.Percent}%");
        if (_shown["reset5"] && five.ResetAt.HasValue) parts.Add($"5h reset {five.ResetAt:HH:mm}");
        if (_shown["week"]) parts.Add($"1w {100 - (int)week.Percent}% left");
        if (_shown.TryGetValue("usedW", out var uw) && uw) parts.Add($"1w used {(int)week.Percent}%");
        if (_shown.TryGetValue("resetW", out var rw) && rw && week.ResetAt.HasValue) parts.Add($"1w reset {week.ResetAt:MM/dd HH:mm}");
        if (_shown.TryGetValue("window5", out var w5) && w5 && five.WindowMinutes.HasValue) parts.Add($"5h/{five.WindowMinutes / 60:0}h");
        if (_shown.TryGetValue("windowW", out var ww) && ww && week.WindowMinutes.HasValue) parts.Add($"1w/{week.WindowMinutes / 10080:0}w");
        if (_shown.TryGetValue("plan", out var plan) && plan && !string.IsNullOrWhiteSpace(five.PlanType)) parts.Add(five.PlanType!);
        if (_shown.TryGetValue("limitName", out var ln) && ln && !string.IsNullOrWhiteSpace(five.LimitName)) parts.Add(five.LimitName!);
        if (_shown.TryGetValue("modelActual", out var ma) && ma && !string.IsNullOrWhiteSpace(five.ModelName)) parts.Add(five.ModelName!);
        UsageText.Text = parts.Count == 0 ? "표시할 항목을 선택하세요" : string.Join("  |  ", parts);
        }
        catch (Exception ex)
        {
            UsageText.Text = "statusline error";
            ConnectionStatus.Text = "Codex CLI 로그인 안 됨 · codex login 필요";
            File.AppendAllText(Path.Combine(AppContext.BaseDirectory, "error.log"), $"{DateTime.Now:O} {ex}\r\n");
        }
    }

    private void Add(List<string> parts, string key, string value) { if (_shown.TryGetValue(key, out var shown) && shown) parts.Add(value); }

    private static string FormatRemaining(TimeSpan remaining)
    {
        if (remaining < TimeSpan.Zero) return "now";
        if (remaining.TotalDays >= 1) return $"{(int)remaining.TotalDays}d {remaining.Hours}h";
        if (remaining.TotalHours >= 1) return $"{(int)remaining.TotalHours}h {remaining.Minutes}m";
        return $"{Math.Max(0, remaining.Minutes)}m";
    }

    private void Settings_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new Window { Title = "Codex CLI statusline 표시 설정", Width = 360, Height = 620, WindowStartupLocation = WindowStartupLocation.CenterOwner, Owner = this, ResizeMode = ResizeMode.NoResize, ShowInTaskbar = false, Topmost = true, Background = new SolidColorBrush(System.Windows.Media.Color.FromRgb(32,33,36)) };
        var panel = new StackPanel { Margin = new Thickness(18) };
        panel.Children.Add(new TextBlock { Text = "Codex CLI statusline 항목", Foreground = System.Windows.Media.Brushes.White, FontSize = 16, Margin = new Thickness(0,0,0,10) });
        panel.Children.Add(new TextBlock { Text = "Codex CLI 로그인 상태입니다", Foreground = System.Windows.Media.Brushes.LightGray, Margin = new Thickness(0, 0, 0, 3) });
        panel.Children.Add(new TextBlock { Text = "아래 선택된 statusline 값은 적용 시 자동 확인됩니다.", Foreground = System.Windows.Media.Brushes.LightGray, Margin = new Thickness(0, 0, 0, 10) });
        panel.Children.Add(new TextBlock { Text = "로그인 필요 시 PowerShell에서\ncodex login을 실행하세요.", Foreground = System.Windows.Media.Brushes.LightGray, Margin = new Thickness(0, 0, 0, 10) });
        var fontLabel = new TextBlock { Text = $"폰트 크기  {UsageText.FontSize:0}pt", Foreground = System.Windows.Media.Brushes.White };
        panel.Children.Add(fontLabel);
        var font = new Slider { Minimum = 10, Maximum = 28, Value = UsageText.FontSize, TickFrequency = 1, IsSnapToTickEnabled = true, Margin = new Thickness(0, 2, 0, 8) };
        font.ValueChanged += (_, _) => { UsageText.FontSize = font.Value; fontLabel.Text = $"폰트 크기  {font.Value:0}pt"; Height = Math.Max(36, font.Value + 20); Width = Math.Max(300, UsageText.ActualWidth + 80); SaveSettings(); };
        panel.Children.Add(font);
        var colorLabel = new TextBlock { Text = $"글자 색상  {_hue:0}°", Foreground = System.Windows.Media.Brushes.White };
        panel.Children.Add(colorLabel);
        var color = new Slider { Minimum = 0, Maximum = 360, Value = _hue, TickFrequency = 10, IsSnapToTickEnabled = true, Margin = new Thickness(0, 2, 0, 10) };
        color.ValueChanged += (_, _) => { _hue = color.Value; colorLabel.Text = $"글자 색상  {_hue:0}°"; UsageText.Foreground = new SolidColorBrush(HsvColor(_hue, 0.85, 1)); SaveSettings(); };
        panel.Children.Add(color);
        var refreshLabel = new TextBlock { Text = $"정보 업데이트 주기  {_refreshMinutes:0}분", Foreground = System.Windows.Media.Brushes.White };
        panel.Children.Add(refreshLabel);
        var refresh = new Slider { Minimum = 1, Maximum = 60, Value = _refreshMinutes, TickFrequency = 1, IsSnapToTickEnabled = true, Margin = new Thickness(0, 2, 0, 10) };
        refresh.ValueChanged += (_, _) => { _refreshMinutes = refresh.Value; refreshLabel.Text = $"정보 업데이트 주기  {_refreshMinutes:0}분"; _refreshTimer.Interval = TimeSpan.FromMinutes(_refreshMinutes); SaveSettings(); };
        panel.Children.Add(refresh);
        var backgroundLabel = new TextBlock { Text = $"검정 배경 투명도  {_backgroundOpacity * 100:0}%", Foreground = System.Windows.Media.Brushes.White };
        panel.Children.Add(backgroundLabel);
        var background = new Slider { Minimum = 0, Maximum = 100, Value = _backgroundOpacity * 100, TickFrequency = 10, IsSnapToTickEnabled = true, Margin = new Thickness(0, 2, 0, 10) };
        background.ValueChanged += (_, _) => { _backgroundOpacity = background.Value / 100d; backgroundLabel.Text = $"검정 배경 투명도  {background.Value:0}%"; PanelBorder.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb((byte)(background.Value * 2.55), 0, 0, 0)); SaveSettings(); };
        panel.Children.Add(background);
        AddCheck(panel, dialog, "5시간 현재 사용량", "used5"); AddCheck(panel, dialog, "1주일 현재 사용량", "usedW");
        var scroll = new ScrollViewer { Height = 430, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = panel };
        AddCheck(panel, dialog, "5시간 향후 사용 남은 비율", "usage5"); AddCheck(panel, dialog, "5시간 reset 시간", "reset5"); AddCheck(panel, dialog, "1주일 향후 사용 남은 비율", "week"); AddCheck(panel, dialog, "1주일 reset 시간", "resetW");
        AddCheck(panel, dialog, "1주일 reset 시간", "resetW"); AddCheck(panel, dialog, "5시간 제한 구간", "window5"); AddCheck(panel, dialog, "1주일 제한 구간", "windowW"); AddCheck(panel, dialog, "요금제 유형", "plan"); AddCheck(panel, dialog, "제한 이름", "limitName"); AddCheck(panel, dialog, "기본 모델명", "modelActual");
        var save = new System.Windows.Controls.Button { Content = "저장 및 적용", Margin = new Thickness(0, 12, 0, 0), Padding = new Thickness(8) }; save.Click += (_, _) => { SaveSettings(); _refreshTimer.Interval = TimeSpan.FromMinutes(_refreshMinutes); _ = RefreshAsync(); dialog.Close(); }; panel.Children.Add(save); dialog.Content = scroll; dialog.ShowDialog(); _ = RefreshAsync();
    }

    private void AddCheck(StackPanel panel, Window dialog, string label, string key)
    {
        if (key is not ("usage5" or "used5" or "reset5" or "week" or "usedW" or "resetW" or "window5" or "windowW" or "plan" or "limitName" or "modelActual")) return;
        var check = new System.Windows.Controls.CheckBox { Content = label, IsChecked = _shown.TryGetValue(key, out var enabled) && enabled, Foreground = System.Windows.Media.Brushes.White, Margin = new Thickness(0, 4, 0, 4) };
        check.Checked += (_, _) => { _shown[key] = true; SaveSettings(); _ = RefreshAsync(); }; check.Unchecked += (_, _) => { _shown[key] = false; SaveSettings(); _ = RefreshAsync(); }; panel.Children.Add(check);
    }

    private static System.Windows.Media.Color HsvColor(double hue, double saturation, double value)
    {
        var c = value * saturation; var x = c * (1 - Math.Abs((hue / 60 % 2) - 1)); var m = value - c;
        (double r, double g, double b) = hue switch { < 60 => (c, x, 0d), < 120 => (x, c, 0d), < 180 => (0d, c, x), < 240 => (0d, x, c), < 300 => (x, 0d, c), _ => (c, 0d, x) };
        return System.Windows.Media.Color.FromRgb((byte)((r + m) * 255), (byte)((g + m) * 255), (byte)((b + m) * 255));
    }

    private void OnClosing(object? sender, CancelEventArgs e)
    {
        SaveSettings();
    }

    public void ExitApplication() { _allowClose = true; System.Windows.Application.Current.Shutdown(); }

    private void LoadSettings()
    {
        try
        {
            if (!File.Exists(SettingsPath)) return;
            var saved = JsonSerializer.Deserialize<SavedSettings>(File.ReadAllText(SettingsPath));
            if (saved is null) return;
            foreach (var item in saved.Shown) _shown[item.Key] = item.Value;
            UsageText.FontSize = Math.Clamp(saved.FontSize, 10, 28); _hue = saved.Hue; _backgroundOpacity = Math.Clamp(saved.BackgroundOpacity, 0, 1); _refreshMinutes = Math.Clamp(saved.RefreshMinutes, 1, 60);
            if (!string.IsNullOrWhiteSpace(saved.ApiKeyEncrypted)) _apiKey = Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(saved.ApiKeyEncrypted), null, DataProtectionScope.CurrentUser));
            UsageText.Foreground = new SolidColorBrush(HsvColor(_hue, 0.85, 1));
            PanelBorder.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb((byte)(_backgroundOpacity * 255), 0, 0, 0));
            if (!double.IsNaN(saved.Left) && !double.IsNaN(saved.Top)) { Left = saved.Left; Top = saved.Top; }
        }
        catch { }
    }

    private void SaveSettings()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
            var encrypted = string.IsNullOrEmpty(_apiKey) ? "" : Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(_apiKey), null, DataProtectionScope.CurrentUser));
            var saved = new SavedSettings { Shown = new Dictionary<string, bool>(_shown), FontSize = UsageText.FontSize, Hue = _hue, BackgroundOpacity = _backgroundOpacity, RefreshMinutes = _refreshMinutes, ApiKeyEncrypted = encrypted, Left = Left, Top = Top };
            File.WriteAllText(SettingsPath, JsonSerializer.Serialize(saved, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch { }
    }
}
