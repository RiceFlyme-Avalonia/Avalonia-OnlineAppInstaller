namespace OnlineAppInstaller.Core;

/// <summary>
/// 内置软件分类清单（复刻 AU3 <c>$AWINGETAPPS</c>）。
/// 命令前缀：<c>winget install …</c> 走 winget；<c>ps|…</c> 走 PowerShell；
/// <c>|cmd|…</c> 之后为安装完成后的后置命令。
/// </summary>
public static class AppCatalog
{
    /// <summary>生成内置清单（顺序与 AU3 一致）。</summary>
    public static List<AppEntry> Build() => new()
    {
        // ---- 运行库（每条同时装 x86 & x64，默认勾选） ----
        Entry("VC++ 05 运行库（x86 & x64）", "运行库",
            @"winget install ""Microsoft.VCRedist.2005.x86"" --accept-source-agreements --accept-package-agreements & winget install ""Microsoft.VCRedist.2005.x64"" --accept-source-agreements --accept-package-agreements", true),
        Entry("VC++ 08 运行库（x86 & x64）", "运行库",
            @"winget install ""Microsoft.VCRedist.2008.x86"" --accept-source-agreements --accept-package-agreements & winget install ""Microsoft.VCRedist.2008.x64"" --accept-source-agreements --accept-package-agreements", true),
        Entry("VC++ 10 运行库（x86 & x64）", "运行库",
            @"winget install ""Microsoft.VCRedist.2010.x86"" --accept-source-agreements --accept-package-agreements & winget install ""Microsoft.VCRedist.2010.x64"" --accept-source-agreements --accept-package-agreements", true),
        Entry("VC++ 12 运行库（x86 & x64）", "运行库",
            @"winget install ""Microsoft.VCRedist.2012.x86"" --accept-source-agreements --accept-package-agreements & winget install ""Microsoft.VCRedist.2012.x64"" --accept-source-agreements --accept-package-agreements", true),
        Entry("VC++ 13 运行库（x86 & x64）", "运行库",
            @"winget install ""Microsoft.VCRedist.2013.x86"" --accept-source-agreements --accept-package-agreements & winget install ""Microsoft.VCRedist.2013.x64"" --accept-source-agreements --accept-package-agreements", true),
        Entry("VC++ V14 运行库（x86 & x64）", "运行库",
            @"winget install ""Microsoft.VCRedist.2015+.x86"" --accept-source-agreements --accept-package-agreements & winget install ""Microsoft.VCRedist.2015+.x64"" --accept-source-agreements --accept-package-agreements", true),

        // ---- 安全防护 ----
        Entry("火绒安全软件", "安全防护", @"winget install ""火绒安全软件"" --accept-source-agreements --accept-package-agreements"),
        Entry("360极速版", "安全防护", @"ps|Invoke-WebRequest ""https://dl.360scdn.com/setupbeta_jisu.exe"" -OutFile ""$env:TEMP\360.exe"" -UseBasicParsing -TimeoutSec 300; & ""$env:TEMP\360.exe"" --silent-install=3_1_1"),

        // ---- 开发工具 ----
        Entry("Python 3.14", "开发工具", @"winget install ""Python.Python.3.14"" --accept-source-agreements --accept-package-agreements"),

        // ---- 通讯聊天 ----
        Entry("QQ 新版(NT)", "通讯聊天", @"winget install ""Tencent.QQ.NT"" --accept-source-agreements --accept-package-agreements"),
        Entry("微信(通用版)", "通讯聊天", @"winget install ""Tencent.WeChat.Universal"" --accept-source-agreements --accept-package-agreements"),
        Entry("企业微信", "通讯聊天", @"winget install ""Tencent.WeCom"" --accept-source-agreements --accept-package-agreements"),

        // ---- 系统组件 ----
        Entry("Edge WebView2 运行时", "系统组件", @"winget install ""Microsoft.EdgeWebView2Runtime"" --accept-source-agreements --accept-package-agreements"),

        // ---- 效率工具 ----
        Entry("Everything 搜索", "效率工具", @"winget install ""voidtools.Everything"" --accept-source-agreements --accept-package-agreements"),
        Entry("7-Zip", "效率工具", @"winget install --id ""7zip.7zip"" --accept-source-agreements --accept-package-agreements"),
        Entry("BongoCat", "效率工具", @"winget install --id ""ayangweb.BongoCat"" --accept-source-agreements --accept-package-agreements"),
        Entry("TrafficMonitor", "效率工具", @"winget install --id ""zhongyang219.TrafficMonitor.Full"" --accept-source-agreements --accept-package-agreements"),

        // ---- 远程协助 ----
        Entry("UU远程", "远程协助", @"winget install --id ""NetEase.UURemote"" --accept-source-agreements --accept-package-agreements"),
        Entry("ToDesk 远程", "远程协助", @"winget install --id ""XPDLT6Q62BFQKZ"" --accept-source-agreements --accept-package-agreements"),
        Entry("向日葵远程", "远程协助", @"winget install --id ""XPDDRBQ2D1N7NJ"" --accept-source-agreements --accept-package-agreements"),

        // ---- 网络工具 ----
        Entry("Watt Toolkit", "网络工具", @"winget install --id ""9MTCFHS560NG"" --accept-source-agreements --accept-package-agreements"),

        // ---- 浏览器 ----
        Entry("Edge 浏览器(装后禁用后台)", "浏览器", @"winget install ""Microsoft.Edge"" --source winget -e --accept-source-agreements --accept-package-agreements|cmd|net stop MicrosoftEdgeElevationService >nul 2>&1 & net stop edgeupdate >nul 2>&1 & net stop edgeupdatem >nul 2>&1 & sc config MicrosoftEdgeElevationService start= disabled >nul 2>&1 & sc config edgeupdate start= disabled >nul 2>&1 & sc config edgeupdatem start= disabled >nul 2>&1"),
        Entry("豆包", "浏览器", @"winget install ""ByteDance.Doubao"" --accept-source-agreements --accept-package-agreements"),
        Entry("谷歌浏览器 Chrome", "浏览器", @"winget install ""Google.Chrome"" --accept-source-agreements --accept-package-agreements"),
        Entry("360极速浏览器 X", "浏览器", @"winget install ""360.360Chrome.X"" --accept-source-agreements --accept-package-agreements"),
        Entry("QQ浏览器", "浏览器", @"winget install ""Tencent.QQBrowser"" --accept-source-agreements --accept-package-agreements"),
        Entry("火狐浏览器", "浏览器", @"winget install ""Mozilla.Firefox.zh-CN"" --accept-source-agreements --accept-package-agreements"),

        // ---- 媒体娱乐 ----
        Entry("酷狗音乐", "媒体娱乐", @"winget install ""XP9K29BW5NFG0P"" --accept-source-agreements --accept-package-agreements"),
        Entry("网易云音乐", "媒体娱乐", @"winget install ""NetEase.CloudMusic"" --accept-source-agreements --accept-package-agreements"),
        Entry("QQ音乐", "媒体娱乐", @"winget install ""Tencent.QQMusic"" --accept-source-agreements --accept-package-agreements"),
        Entry("洛雪音乐", "媒体娱乐", @"winget install ""lyswhut.lx-music-desktop"" --accept-source-agreements --accept-package-agreements"),
        Entry("PotPlayer", "媒体娱乐", @"winget install ""Daum.PotPlayer"" --accept-source-agreements --accept-package-agreements"),
        Entry("抖音", "媒体娱乐", @"winget install ""ByteDance.Douyin"" --accept-source-agreements --accept-package-agreements"),

        // ---- 输入法 ----
        Entry("手心输入法", "输入法", @"winget install ""360.PalmInput"" --accept-source-agreements --accept-package-agreements"),
        Entry("搜狗输入法", "输入法", @"winget install ""Sogou.SogouInput"" --accept-source-agreements --accept-package-agreements"),
        Entry("微信输入法", "输入法", @"winget install ""Tencent.WeType"" --accept-source-agreements --accept-package-agreements"),

        // ---- 网盘存储 ----
        Entry("123云盘", "网盘存储", @"winget install ""123.123pan"" --accept-source-agreements --accept-package-agreements"),
        Entry("百度网盘", "网盘存储", @"winget install ""Baidu.BaiduNetdisk"" --accept-source-agreements --accept-package-agreements"),
        Entry("夸克网盘", "网盘存储", @"winget install ""Alibaba.QuarkCloudDrive"" --accept-source-agreements --accept-package-agreements"),
        Entry("UC网盘", "网盘存储", @"winget install ""Alibaba.UCCloudDrive"" --accept-source-agreements --accept-package-agreements"),

        // ---- 下载工具 ----
        Entry("迅雷", "下载工具", @"winget install ""Thunder.Thunder"" --accept-source-agreements --accept-package-agreements"),
        Entry("IDM 下载器", "下载工具", @"winget install ""Tonec.InternetDownloadManager"" --accept-source-agreements --accept-package-agreements"),
    };

    private static AppEntry Entry(string name, string category, string command, bool defaultSelected = false) => new()
    {
        Name = name,
        Category = category,
        Command = command,
        DefaultSelected = defaultSelected,
    };
}
