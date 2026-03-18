# CcgSwitch Cross-Platform

AI 工具 API 配置切换器，支持 Claude Code、Gemini CLI、Codex、OpenCode、Droid CLI 五个工具的 API 端点和密钥一键切换。

基于 .NET 8 + Avalonia UI 构建，支持 macOS 和 Windows。

## 功能特性

- 管理多个 API 配置（Base URL + API Key）
- 一键切换激活配置，自动写入对应工具的配置文件
- API 端点速度测试（批量并行）
- 模型列表查询与搜索
- 切换历史记录（最近 20 条）
- 首次启动自动检测系统当前配置

## 支持的工具

| 工具 | 配置文件路径 |
|------|-------------|
| Claude Code | `~/.claude/settings.json` |
| Gemini CLI | `~/.gemini/.env` + `settings.json` |
| Codex | `~/.codex/auth.json` + `config.toml` |
| OpenCode | `~/.config/opencode/opencode.json` |
| Droid CLI | `~/.factory/config.json` |

## 环境要求

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)

## 开发运行

```bash
dotnet run --project CcgSwitchCross.Desktop
```

## 打包发布

### macOS — Apple Silicon (M1/M2/M3/M4)

```bash
dotnet publish CcgSwitchCross.Desktop/CcgSwitchCross.Desktop.csproj \
  -c Release \
  -r osx-arm64 \
  --self-contained true \
  -p:PublishSingleFile=true \
  -p:IncludeNativeLibrariesForSelfExtract=true \
  -o publish/osx-arm64
```

产物位于 `publish/osx-arm64/CcgSwitchCross.Desktop`

### macOS — Intel (x64)

```bash
dotnet publish CcgSwitchCross.Desktop/CcgSwitchCross.Desktop.csproj \
  -c Release \
  -r osx-x64 \
  --self-contained true \
  -p:PublishSingleFile=true \
  -p:IncludeNativeLibrariesForSelfExtract=true \
  -o publish/osx-x64
```

产物位于 `publish/osx-x64/CcgSwitchCross.Desktop`

### Windows — x64

```powershell
dotnet publish CcgSwitchCross.Desktop\CcgSwitchCross.Desktop.csproj `
  -c Release `
  -r win-x64 `
  --self-contained true `
  -p:PublishSingleFile=true `
  -p:IncludeNativeLibrariesForSelfExtract=true `
  -o publish\win-x64
```

产物位于 `publish\win-x64\CcgSwitchCross.Desktop.exe`

### Windows — ARM64

```powershell
dotnet publish CcgSwitchCross.Desktop\CcgSwitchCross.Desktop.csproj `
  -c Release `
  -r win-arm64 `
  --self-contained true `
  -p:PublishSingleFile=true `
  -p:IncludeNativeLibrariesForSelfExtract=true `
  -o publish\win-arm64
```

产物位于 `publish\win-arm64\CcgSwitchCross.Desktop.exe`

### 参数说明

| 参数 | 说明 |
|------|------|
| `-c Release` | Release 模式编译 |
| `-r <RID>` | 目标运行时：`osx-arm64`、`osx-x64`、`win-x64`、`win-arm64` |
| `--self-contained true` | 包含 .NET 运行时，用户无需安装 .NET |
| `-p:PublishSingleFile=true` | 打包为单个可执行文件 |
| `-p:IncludeNativeLibrariesForSelfExtract=true` | 将原生库一并打包 |

> 如果不需要自包含运行时（目标机器已安装 .NET 8），可去掉 `--self-contained true` 以减小文件体积。

## 项目结构

```
CcgSwitchCross/
├── CcgSwitchCross/              # 共享核心库
│   ├── Models/                  # 数据模型
│   ├── ViewModels/              # MVVM ViewModel
│   ├── Views/                   # Avalonia UI 视图
│   ├── Services/                # 服务层（存储、API、配置同步）
│   ├── Converters/              # 值转换器
│   └── Assets/Icons/            # SVG 图标
└── CcgSwitchCross.Desktop/     # 桌面入口 (Mac/Windows)
```

## 数据存储

应用数据保存在：
- **macOS**: `~/Library/Application Support/CcgSwitch/app_data.json`
- **Windows**: `%APPDATA%\CcgSwitch\app_data.json`

## 技术栈

- .NET 8
- Avalonia UI 11.3
- CommunityToolkit.Mvvm 8.4
- Avalonia.Svg.Skia
- Tomlyn (TOML 解析)
