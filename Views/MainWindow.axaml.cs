using System.Collections.ObjectModel;
using System.Text;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Threading;
using OnlineAppInstaller.Core;

namespace OnlineAppInstaller.Views;

public partial class MainWindow : Window
{
    private readonly OnlineConfig _config = new();
    private readonly ObservableCollection<AppGroup> _groups = new();

    /// <summary>是否正在后台执行任务（执行期间禁用操作按钮）。</summary>
    private bool _busy;
    private CancellationTokenSource? _cts;

    private static string LogPath => Path.Combine(SettingsStore.ResolveOutputRoot(), "wg.log");

    public MainWindow()
    {
        InitializeComponent();
        ctlGroups.ItemsSource = _groups;
        LoadPersistedConfig();
        BuildGroups();
        WireEvents();
        LoadLogTail();
    }

    // ===================== 配置持久化 =====================

    private void LoadPersistedConfig()
    {
        var saved = SettingsStore.Load();
        if (saved == null) return;
        _config.SelectedAppIds = saved.SelectedAppIds ?? new();
    }

    private void SaveConfig()
    {
        _config.SelectedAppIds = _groups
            .SelectMany(g => g.Items)
            .Where(a => a.Selected)
            .Select(a => a.Id)
            .ToList();
        SettingsStore.Save(_config);
    }

    private void BuildGroups()
    {
        _groups.Clear();
        var entries = AppCatalog.Build();
        // 首次启动（配置未存过选择）套用默认勾选（运行库双架构）；已有选择按配置恢复。
        bool firstRun = _config.SelectedAppIds.Count == 0;
        foreach (var group in entries.GroupBy(a => a.Category))
        {
            var g = new AppGroup { Category = group.Key };
            foreach (var app in group)
            {
                app.Selected = firstRun ? app.DefaultSelected : _config.SelectedAppIds.Contains(app.Id);
                g.Items.Add(app);
            }
            _groups.Add(g);
        }
    }

    // ===================== 事件接线 =====================

    private void WireEvents()
    {
        btnIntegrate.Click += OnIntegrateClick;
        btnInstall.Click += OnInstallClick;
        btnUpgrade.Click += OnUpgradeClick;
    }

    // ===================== 集成 WinGet =====================

    private async void OnIntegrateClick(object? sender, RoutedEventArgs e)
    {
        if (_busy) return;
        _busy = true;
        SetBusy(true);
        AppendLog("════ 开始集成 WinGet ════");

        _cts = new CancellationTokenSource();
        bool ok = await Task.Run(() => WingetService.IntegrateAsync(AppendLog, _cts.Token), _cts.Token);

        _busy = false;
        SetBusy(false);
        AppendLog(ok ? "WinGet 集成流程结束。" : "WinGet 集成未完成，请查看上方提示。");
    }

    // ===================== 安装已选 =====================

    private async void OnInstallClick(object? sender, RoutedEventArgs e)
    {
        if (_busy) return;

        var picked = _groups.SelectMany(g => g.Items).Where(a => a.Selected).ToList();
        if (picked.Count == 0)
        {
            AppendLog("未勾选任何软件，请先在列表中勾选要安装的应用。");
            return;
        }

        SaveConfig();
        _busy = true;
        SetBusy(true);
        _cts = new CancellationTokenSource();
        AppendLog($"════ 开始安装已选应用（共 {picked.Count} 项）════");

        foreach (var app in picked)
        {
            if (_cts.IsCancellationRequested) break;
            try
            {
                var result = await WingetService.InstallEntryAsync(app, AppendLog, _cts.Token);
                app.Status = result.Status;
            }
            catch (Exception ex)
            {
                app.Status = "安装失败";
                AppendLog($"[{app.Name}] 异常：{ex.Message}");
            }
        }

        _busy = false;
        SetBusy(false);
        AppendLog("安装流程结束。");
    }

    // ===================== 升级所有 =====================

    private async void OnUpgradeClick(object? sender, RoutedEventArgs e)
    {
        if (_busy) return;
        _busy = true;
        SetBusy(true);
        _cts = new CancellationTokenSource();
        AppendLog("════ 开始升级所有软件 ════");

        await Task.Run(() => WingetService.UpgradeAllAsync(AppendLog, _cts.Token), _cts.Token);

        _busy = false;
        SetBusy(false);
        AppendLog("升级流程结束。");
    }

    // ===================== 日志回填 =====================

    private void AppendLog(string message)
    {
        Dispatcher.UIThread.Post(() =>
        {
            txtLog.Text += message + Environment.NewLine;
            try { File.AppendAllText(LogPath, message + Environment.NewLine, new UTF8Encoding(false)); }
            catch { /* 日志写入失败不阻断主流程 */ }
        });
    }

    private void LoadLogTail()
    {
        try
        {
            if (!File.Exists(LogPath)) return;
            string data = File.ReadAllText(LogPath, Encoding.UTF8);
            if (data.Length > 40000) data = data[^40000..];
            txtLog.Text = data;
        }
        catch { /* 日志读取失败忽略 */ }
    }

    private void SetBusy(bool busy)
    {
        btnIntegrate.IsEnabled = !busy;
        btnInstall.IsEnabled = !busy;
        btnUpgrade.IsEnabled = !busy;
    }
}
