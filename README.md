<h1 align="center">Avalonia.WinUI</h1>

<p align="center">Avalonia.WinUI 为 Avalonia 桌面应用提供了 WinUI 3 风格的控件和 Fluent 2 主题。</p>

<p align="center">
  <a href="#运行画廊">运行画廊</a>&emsp;
  <a href="#安装与配置">安装</a>&emsp;
  <a href="CONTROL-GUIDE.md">控件指南</a>&emsp;
  <a href="changelogs/2.0.0.md">2.0.0 更新记录</a>
</p>

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="assets/readme/controls-dark.webp">
  <img width="100%" src="assets/readme/controls-light.webp" alt="相册界面展示了评分、分页、日历、下拉框、滑块、按钮、进度环和开关的组合效果。">
</picture>

## 运行画廊

Windows 用户安装 .NET 8 运行时后，可以解压[示例画廊](https://github.com/dlqw/Avalonia.WinUI/releases/download/v2.0.0/Avalonia.WinUI.Gallery-2.0.0.zip)，运行 `Avalonia.WinUI.Gallery.exe`。

如果你已安装 .NET 8 SDK，也可以在仓库根目录运行画廊。

```powershell
dotnet run --project samples/Avalonia.WinUI.Gallery -c Release
```

你可以按 `Ctrl + F` 搜索控件，调整示例参数，再展开 **Source code** 查看代码。

<details>
<summary>画廊首页截图</summary>

![画廊首页展示了控件分类、搜索框和最近新增或更新的示例。](assets/readme/gallery.png)

</details>

## 控件与主题

| 使用指南 | 相关控件 |
| --- | --- |
| [页面导航](CONTROL-GUIDE.md#如何保存和恢复页面)　[双栏布局](CONTROL-GUIDE.md#如何使用固定表头和自适应窗格) | `NavigationView` `Frame` `TabView` `TwoPaneView` |
| [搜索建议](CONTROL-GUIDE.md#应用如何处理下拉选择和搜索建议)　[日期选择](CONTROL-GUIDE.md#如何使用日历和日期选择器) | `AutoSuggestBox` `NumberBox` `CalendarView` `DatePicker` |
| [列表选择](CONTROL-GUIDE.md#如何使用列表和网格)　[集合动画](CONTROL-GUIDE.md#如何为集合变化添加动画) | `ListView` `GridView` `TreeView` `TableView` `Chart` |
| [浮窗定位](CONTROL-GUIDE.md#如何定位浮窗和菜单)　[显示通知](CONTROL-GUIDE.md#如何显示通知和树形数据) | `ContentDialog` `Flyout` `TeachingTip` `InfoBar` |
| [窗口背景](CONTROL-GUIDE.md#如何使用标题栏和窗口背景)　[命令栏](CONTROL-GUIDE.md#如何控制命令栏的标签和菜单) | `TitleBar` `CommandBar` `MenuBar` `MenuFlyout` |
| [播放控制](CONTROL-GUIDE.md#如何自定义播放栏和富文本框)　[地图示例](CONTROL-GUIDE.md#如何运行浏览器和地图示例) | `MediaPlayerElement` `MapControl` `WebView2` |

## 安装与配置

Avalonia.WinUI 2.0.0 使用了 .NET 8 和 Avalonia 11.3.20。如果你正在从 1.x 升级，请参阅[迁移说明](CONTROL-GUIDE.md#迁移现有应用)。

### 安装本地 NuGet 包

你可以下载 [Avalonia.WinUI.2.0.0.nupkg](https://github.com/dlqw/Avalonia.WinUI/releases/download/v2.0.0/Avalonia.WinUI.2.0.0.nupkg)，然后在包所在目录用 PowerShell 注册本地包源。如果该目录已经注册，你可以跳过这一步。

```powershell
dotnet nuget add source "$PWD" --name Avalonia-WinUI-Local
```

<details>
<summary>从源码打包</summary>

你也可以在仓库根目录打包，无需下载现成的包。如果输出目录已经注册，你只需运行第一条命令。

```powershell
dotnet pack src/Avalonia.WinUI -c Release -o artifacts/packages
dotnet nuget add source "$PWD/artifacts/packages" --name Avalonia-WinUI-Local
```

</details>

配置好包源后，你就可以在应用的项目目录中安装控件库。

```powershell
dotnet add package Avalonia.WinUI --version 2.0.0
```

### 加载主题

`WinUITheme` 已经包含了 `FluentTheme`。你可以在 `App.axaml` 中声明 `winui` 命名空间，用 `<winui:WinUITheme />` 替换 `<FluentTheme />`，并保留原有的 `x:Class` 和其他样式。

```xml
<Application xmlns="https://github.com/avaloniaui"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             xmlns:winui="https://avalonia.winui"
             x:Class="Demo.App">
  <Application.Styles>
    <winui:WinUITheme />
  </Application.Styles>
</Application>
```

应用重新启动后，现有的按钮和输入框会采用新主题。页面声明相同的 `winui` 命名空间后，就可以使用[控件指南](CONTROL-GUIDE.md)中的 AXAML 示例。

## 平台与依赖

部分 API 与 Windows App SDK 存在差异。字体、图标和窗口材质的显示效果会随运行环境变化。

- [网页示例](CONTROL-GUIDE.md#如何运行浏览器和地图示例)会在 Windows 上使用 Microsoft Edge WebView2 运行时。
- [媒体播放](CONTROL-GUIDE.md#如何自定义播放栏和富文本框)需要 LibVLC。Windows 版画廊已经包含了 LibVLC，其他系统上的画廊会使用本机安装的版本。

## 版权与许可

Copyright (c) 2026 rdququ

本项目的原创代码采用了 [MIT 许可证](LICENSE)。分发代码或其重要部分时，你需要保留版权声明和许可全文。

画廊使用了微软 [WinUI Gallery](https://github.com/microsoft/WinUI-Gallery) 的部分示例资源。第三方素材和依赖项的授权范围见[第三方声明](THIRD-PARTY-NOTICES.md)。

本项目由社区独立维护，与 Microsoft 和 Avalonia 团队没有官方隶属关系。
