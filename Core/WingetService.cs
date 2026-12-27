using System.Diagnostics;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;

namespace OnlineAppInstaller.Core;

/// <summary>单条安装结果。</summary>
public record InstallResult(string Name, string Status, bool Ok);

/// <summary>
/// winget / PowerShell 在线安装服务，复刻 AU3 <c>_WINGETRUN / _WINGETPATH / _WINGETINSTALLPKG</c>。
/// 命令前缀：<c>winget install …</c>；<c>ps|…</c>；<c>|cmd|…</c> 为安装后置命令。
/// </summary>
public static class WingetService
{
    private static string WorkDir => Path.Combine(Path.GetTempPath(), "OnlineAppInstaller");

    private const string BundleUrl = "https://github.com/microsoft/winget-cli/releases/latest/download/Microsoft.DesktopAppInstaller_8wekyb3d8bbwe.msixbundle";
    private const string VcLibs64 = "https://aka.ms/Microsoft.VCLibs.x64.14.00.Desktop.appx";
    private const string VcLibs86 = "https://aka.ms/Microsoft.VCLibs.x86.14.00.Desktop.appx";
    private const string UiXaml = "https://github.com/microsoft/microsoft-ui-xaml/releases/latest/download/Microsoft.UI.Xaml.2.8.x64.appx";

    /// <summary>探测本机 winget.exe 全路径；未安装返回空串。</summary>
    public static string ResolveWingetPath()
    {
        string? host = PwshHost.Resolve();
        if (string.IsNullOrEmpty(host)) return "";
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = host,
                Arguments = "-NoProfile -Command \"(Get-AppxPackage Microsoft.DesktopAppInstaller).InstallLocation\"",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
                StandardOutputEncoding = Encoding.UTF8,
            };
            using var p = Process.Start(psi);
            if (p == null) return "";
            string loc = p.StandardOutput.ReadToEnd().Trim();
            p.WaitForExit(10000);
            if (string.IsNullOrEmpty(loc)) return "";
            string exe = Path.Combine(loc, "winget.exe");
            return File.Exists(exe) ? exe : "";
        }
        catch { return ""; }
    }

    /// <summary>读取 winget 版本号；异常或不可用返回空串。</summary>
    public static string GetVersion()
    {
        string winget = ResolveWingetPath();
        if (string.IsNullOrEmpty(winget)) return "";
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = Environment.GetEnvironmentVariable("ComSpec") ?? "cmd.exe",
                Arguments = $"/c \"{winget}\" --version",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
                StandardOutputEncoding = Encoding.UTF8,
            };
            using var p = Process.Start(psi);
            if (p == null) return "";
            string output = p.StandardOutput.ReadToEnd().Trim();
            p.WaitForExit(10000);
            if (output.Contains("error", StringComparison.OrdinalIgnoreCase)) return "";
            if (output.Contains("程序包标识符")) return "";
            return output;
        }
        catch { return ""; }
    }

    /// <summary>
    /// 解析条目命令：拆出主命令与后置命令；主命令为 ps| 前缀或 winget/cmd 直跑。
    /// </summary>
    private static (string Main, string After, bool IsPs) ParseCommand(string command)
    {
        string after = "";
        string main = command;
        int sep = main.IndexOf("|cmd|", StringComparison.Ordinal);
        if (sep > 0)
        {
            after = main[(sep + 5)..];
            main = main[..(sep - 1)];
        }

        bool isPs = main.StartsWith("ps|", StringComparison.Ordinal);
        if (isPs) main = main[3..];
        return (main, after, isPs);
    }

    /// <summary>安装单个条目，回写日志，返回状态。</summary>
    public static async Task<InstallResult> InstallEntryAsync(AppEntry entry, Action<string> log, CancellationToken ct)
    {
        var (main, after, isPs) = ParseCommand(entry.Command);
        log($"[{entry.Name}] 开始安装…");

        string output;
        if (isPs)
        {
            output = await RunPowerShellAsync(main, ct);
            log($"[{entry.Name}] 执行完成");
            RunAfterCommand(after);
            return new InstallResult(entry.Name, "执行完成", true);
        }

        // winget 开头：替换为 winget.exe 全路径
        string winget = ResolveWingetPath();
        if (main.StartsWith("winget", StringComparison.Ordinal) && !string.IsNullOrEmpty(winget))
            main = Regex.Replace(main, "^winget\\s", $"\"{winget}\" ");

        output = await RunCmdAsync(main, ct);
        string status = JudgeStatus(output);
        RunAfterCommand(after);
        log($"[{entry.Name}] {status}");
        return new InstallResult(entry.Name, status,
            status is "安装成功" or "已安装无需升级" or "已是最新" or "执行完成");
    }

    /// <summary>按输出文本判定安装状态（复刻 AU3 口径）。</summary>
    private static string JudgeStatus(string output)
    {
        string s = output.ToLowerInvariant();
        if (s.Contains("successfully installed")) return "安装成功";
        if (s.Contains("already installed") || s.Contains("已安装")) return "已安装无需升级";
        if (s.Contains("no applicable update found")) return "已是最新";
        if (s.Contains("no package found matching input criteria")) return "未找到该应用";
        if (s.Contains("no installed package found")) return "未安装（无法升级）";
        if (s.Contains("error") || s.Contains("failed")) return "安装失败";
        return "执行完成";
    }

    /// <summary>运行 PowerShell 脚本（写临时 ps1），返回合并输出。</summary>
    private static async Task<string> RunPowerShellAsync(string script, CancellationToken ct)
    {
        string? host = PwshHost.Resolve();
        if (string.IsNullOrEmpty(host))
            return "当前环境未找到 PowerShell 运行时（pwsh-min），无法执行该操作；请在完整系统中使用，或把 pwsh-min 放到程序父目录/盘根 PEtools 文件夹。";
        Directory.CreateDirectory(WorkDir);
        string ps1 = Path.Combine(WorkDir, "wgbatch.ps1");
        File.WriteAllText(ps1, script, new UTF8Encoding(false));

        var psi = new ProcessStartInfo
        {
            FileName = host,
            Arguments = $"-NoProfile -ExecutionPolicy Bypass -File \"{ps1}\"",
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
        };
        using var p = Process.Start(psi);
        if (p == null) return "";
        string stdout = await p.StandardOutput.ReadToEndAsync(ct);
        string stderr = await p.StandardError.ReadToEndAsync(ct);
        await p.WaitForExitAsync(ct);
        return stdout + Environment.NewLine + stderr;
    }

    /// <summary>运行 cmd /c 命令，实时解析进度百分比并回写，返回合并输出。</summary>
    private static async Task<string> RunCmdAsync(string command, CancellationToken ct)
    {
        var psi = new ProcessStartInfo
        {
            FileName = Environment.GetEnvironmentVariable("ComSpec") ?? "cmd.exe",
            Arguments = $"/c {command}",
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
        };
        using var p = Process.Start(psi);
        if (p == null) return "";
        string output = await p.StandardOutput.ReadToEndAsync(ct);
        string stderr = await p.StandardError.ReadToEndAsync(ct);
        await p.WaitForExitAsync(ct);
        return output + Environment.NewLine + stderr;
    }

    /// <summary>执行安装后置命令（如禁用 Edge 后台服务），失败静默。</summary>
    private static void RunAfterCommand(string after)
    {
        if (string.IsNullOrWhiteSpace(after)) return;
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = Environment.GetEnvironmentVariable("ComSpec") ?? "cmd.exe",
                Arguments = $"/c {after}",
                UseShellExecute = false,
                CreateNoWindow = true,
            };
            using var p = Process.Start(psi);
            p?.WaitForExit(60000);
        }
        catch { /* 后置命令失败不阻断主流程 */ }
    }

    /// <summary>
    /// 集成 WinGet：下载 msixbundle 与依赖 appx → Add-AppxPackage → 验证。
    /// 已安装则直接返回 true。
    /// </summary>
    public static async Task<bool> IntegrateAsync(Action<string> log, CancellationToken ct)
    {
        if (!string.IsNullOrEmpty(ResolveWingetPath()))
        {
            log("本机已安装 WinGet，无需重复集成。");
            return true;
        }

        string? host = PwshHost.Resolve();
        if (string.IsNullOrEmpty(host))
        {
            log("当前环境未找到 PowerShell 运行时（pwsh-min），无法集成 WinGet；请在完整系统中操作，或携带 pwsh-min。");
            return false;
        }

        Directory.CreateDirectory(WorkDir);
        string bundle = Path.Combine(WorkDir, "winget.msixbundle");
        string vc64 = Path.Combine(WorkDir, "vclibs64.appx");
        string vc86 = Path.Combine(WorkDir, "vclibs86.appx");
        string uiXaml = Path.Combine(WorkDir, "uixaml.appx");

        try
        {
            log("正在下载 WinGet 程序包与依赖…");
            await DownloadAsync(BundleUrl, bundle, ct);
            await DownloadAsync(VcLibs64, vc64, ct);
            await DownloadAsync(VcLibs86, vc86, ct);
            await DownloadAsync(UiXaml, uiXaml, ct);

            string code =
                "$ErrorActionPreference = 'Continue'\r\n" +
                $"foreach ($p in @('{vc64}','{vc86}','{uiXaml}')) {{ if (Test-Path $p) {{ try {{ Add-AppxPackage $p -ErrorAction Stop }} catch {{}} }} }}\r\n" +
                $"try {{ Add-AppxPackage -Path '{bundle}' -ErrorAction Stop }} catch {{}}\r\n" +
                "if (Get-AppxPackage Microsoft.DesktopAppInstaller) { 'OK' }";

            var psi = new ProcessStartInfo
            {
                FileName = host,
                Arguments = "-NoProfile -ExecutionPolicy Bypass -Command \"" + code.Replace("\"", "\\\"") + "\"",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
                StandardOutputEncoding = Encoding.UTF8,
            };
            using var p = Process.Start(psi);
            if (p == null) { log("WinGet 集成启动失败。"); return false; }
            string result = await p.StandardOutput.ReadToEndAsync(ct);
            await p.WaitForExitAsync(ct);

            bool ok = result.Contains("OK") || !string.IsNullOrEmpty(ResolveWingetPath());
            log(ok ? "WinGet 集成完成。" : "WinGet 集成未成功，请查看系统提示。");
            return ok;
        }
        catch (Exception ex)
        {
            log($"WinGet 集成失败：{ex.Message}");
            return false;
        }
    }

    /// <summary>升级所有已安装软件。</summary>
    public static async Task UpgradeAllAsync(Action<string> log, CancellationToken ct)
    {
        string winget = ResolveWingetPath();
        if (string.IsNullOrEmpty(winget))
        {
            log("未检测到 WinGet，请先点击【集成 WinGet】。");
            return;
        }
        log("正在升级所有软件…");
        await RunCmdAsync($"\"{winget}\" upgrade --all --accept-source-agreements --disable-interactivity", ct);
        log("升级流程结束。");
    }

    /// <summary>HttpClient 下载到本地文件。</summary>
    private static async Task DownloadAsync(string url, string dest, CancellationToken ct)
    {
        using var http = new HttpClient();
        http.Timeout = TimeSpan.FromMinutes(5);
        var bytes = await http.GetByteArrayAsync(url, ct);
        File.WriteAllBytes(dest, bytes);
    }
}
