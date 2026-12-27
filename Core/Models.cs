using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;

namespace OnlineAppInstaller.Core;

/// <summary>单个可在线安装的软件条目（复刻 AU3 <c>$AWINGETAPPS</c>：名称 / 分类 / 命令）。</summary>
public class AppEntry : INotifyPropertyChanged
{
    /// <summary>清单内稳定标识。</summary>
    public string Id { get; set; } = Guid.NewGuid().ToString("N");

    /// <summary>软件显示名。</summary>
    public string Name { get; set; } = "";

    /// <summary>分类（运行库 / 安全防护 / 浏览器 …）。</summary>
    public string Category { get; set; } = "";

    /// <summary>原始安装命令：前缀 <c>winget</c> / <c>ps|</c>，可带 <c>|cmd|</c> 后置命令。</summary>
    public string Command { get; set; } = "";

    /// <summary>首次启动是否默认勾选（运行库双架构默认勾选），不持久化。</summary>
    [JsonIgnore]
    public bool DefaultSelected { get; set; }

    private bool _selected;
    private string _status = "";

    /// <summary>是否勾选待安装。</summary>
    public bool Selected
    {
        get => _selected;
        set { _selected = value; OnPropertyChanged(); }
    }

    /// <summary>最近一次执行状态（运行态，不持久化）。</summary>
    [JsonIgnore]
    public string Status
    {
        get => _status;
        set { _status = value; OnPropertyChanged(); }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

/// <summary>在线安装器持久化配置（仅记录勾选集合）。</summary>
public class OnlineConfig
{
    /// <summary>上次勾选的软件 Id 列表。</summary>
    public List<string> SelectedAppIds { get; set; } = new();
}

/// <summary>按分类聚合的清单分组，供界面分组渲染。</summary>
public class AppGroup
{
    /// <summary>分类名。</summary>
    public string Category { get; set; } = "";

    /// <summary>分组内软件条目。</summary>
    public ObservableCollection<AppEntry> Items { get; } = new();
}
