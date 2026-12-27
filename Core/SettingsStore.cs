using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace OnlineAppInstaller.Core;

/// <summary>配置 JSON 读写：无 BOM UTF-8；读取显式 UTF-8，避免系统默认 GBK 解码乱码。</summary>
public static class SettingsStore
{
    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        TypeInfoResolver = AppSettingsJsonContext.Default,
        // 不转义非 ASCII 字符，中文/路径原样写入 UTF-8，避免文件里出现 \uXXXX 转义
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private static string SettingsPath => Path.Combine(ResolveOutputRoot(), "settings.json");

    /// <summary>定位产物根目录：单文件发布下优先 exe 同级；开发态向上查找含 csproj 的目录。</summary>
    public static string ResolveOutputRoot()
    {
        string? exeDir = null;
        try
        {
            if (!string.IsNullOrWhiteSpace(Environment.ProcessPath))
                exeDir = Path.GetDirectoryName(Environment.ProcessPath);
        }
        catch { /* 取进程路径失败时回退 BaseDirectory */ }

        string startDir = exeDir ?? AppContext.BaseDirectory;
        var cur = new DirectoryInfo(startDir);
        while (cur != null)
        {
            try
            {
                if (Directory.EnumerateFiles(cur.FullName, "*.csproj").Any())
                    return cur.FullName;
            }
            catch { /* 无权限枚举的目录跳过 */ }
            cur = cur.Parent;
        }
        return startDir;
    }

    /// <summary>持久化配置；异常落 settings-error.log，不静默吞掉。</summary>
    public static void Save(OnlineConfig config)
    {
        string root;
        try { root = ResolveOutputRoot(); }
        catch { root = AppContext.BaseDirectory; }

        try
        {
            Directory.CreateDirectory(root);
            string json = JsonSerializer.Serialize(config, JsonOpts);
            File.WriteAllText(Path.Combine(root, "settings.json"), json, new UTF8Encoding(false));
        }
        catch (Exception ex)
        {
            try
            {
                Directory.CreateDirectory(root);
                File.AppendAllText(
                    Path.Combine(root, "settings-error.log"),
                    $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {ex.GetType().FullName}: {ex.Message}\r\n",
                    new UTF8Encoding(false));
            }
            catch { /* 错误日志也写失败则放弃 */ }
        }
    }

    public static OnlineConfig? Load()
    {
        try
        {
            if (!File.Exists(SettingsPath)) return null;
            string json = File.ReadAllText(SettingsPath, Encoding.UTF8);
            return JsonSerializer.Deserialize<OnlineConfig>(json, JsonOpts);
        }
        catch { return null; }
    }
}
