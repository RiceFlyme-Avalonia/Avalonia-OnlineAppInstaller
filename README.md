# Avalonia-OnlineAppInstaller 软件在线安装器

基于 **Avalonia UI 12 + .NET 10（C#）** 的在线软件安装与批量升级工具，内置软件分类清单，通过 **WinGet / PowerShell** 完成静默安装，支持双架构与常见运行库选择。

> 当前版本：**v1.0.0**　|　目标框架：`net10.0-windows`　|　平台：Windows 10/11 x64（含 ARM64 选项）

## 功能特性

- **分类软件清单**：内置常用软件分类与条目，可勾选后批量安装，支持按名称搜索。
- **WinGet 安装**：优先调用系统自带的 Windows Package Manager（`winget`）进行搜索、安装与升级。
- **PowerShell 兜底**：在 WinGet 不可用或需要自定义安装参数时，通过 PowerShell 脚本/命令完成安装。
- **批量升级**：一键检测并升级已安装的软件包。
- **架构与运行库**：支持 x64 / ARM64 架构选择，可按需要安装 Visual C++ 运行库等依赖。
- **安装状态反馈**：实时输出安装日志、成功/失败状态与进度。
- **单实例唤醒**：重复启动时激活已有窗口。
- **PE 兼容降级**：在无 PowerShell 的 PE 环境中，依赖脚本的安装能力会明确提示并降级，不影响界面与清单查看。

## 技术栈

- .NET 10（`net10.0-windows`）、C#、Avalonia UI 12.1.5
- WinGet CLI、PowerShell（可选用精简版 `pwsh-min` 兜底）
- JSON 清单与设置持久化
- 单文件自包含发布（`PublishSingleFile` + 裁剪）

## 环境要求

- Windows 10/11；在线安装需要可访问软件源与网络。
- 推荐安装 [App Installer（WinGet）](https://learn.microsoft.com/windows/package-manager/)；缺失时可走 PowerShell 方案。
- 开发构建需安装 [.NET 10 SDK](https://dotnet.microsoft.com/download)。

## 构建

```powershell
dotnet restore
dotnet build -c Release
```

```powershell
dotnet publish -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true `
  -o publish
```

## 目录结构

```
Avalonia-OnlineAppInstaller/
├─ Assets/        # 图标等资源
├─ Core/          # 软件清单模型、WinGet/PowerShell 调用、升级、PwshHost 等
├─ Views/         # 主窗口与分类/设置页面
├─ App.axaml(.cs)
├─ Program.cs
├─ app.manifest
├─ OnlineAppInstaller.csproj
└─ 发布.ps1
```

## 配置与数据

- `settings.json`：记录已选软件 ID 等（默认空列表，首次运行可自动生成）。
- 软件清单与安装参数以代码/数据文件维护，可按实际需要扩展。

## 免责声明

- 本项目仅供学习与技术交流，按“现状”提供。
- 在线安装会从软件官方源或第三方源下载并执行安装程序，请确认网络与来源可信；软件版权归各自权利人所有。
- 批量安装/升级可能修改系统，建议先在测试环境验证；因安装包、网络或误操作导致的问题由使用者承担。


<!-- SCREENSHOTS:START -->
## 界面预览

![在线安装与运行库选择](docs/screenshots/01-main.png)

<!-- SCREENSHOTS:END -->

## 许可
本项目基于 [MIT License](LICENSE) 开源，版权所有 © 2026 RiceFlyme。

> 第三方组件（如 Avalonia 等 NuGet 依赖）遵循其各自许可证，具体以各依赖包内的 LICENSE 为准。
