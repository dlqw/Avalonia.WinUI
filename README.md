<h1 align="center">Avalonia.WinUI</h1>

<p align="center">这套控件库为 Avalonia 提供了 WinUI 3 风格的桌面控件和 Fluent 2 主题。</p>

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

[示例画廊](samples/Avalonia.WinUI.Gallery)的[主目录](samples/Avalonia.WinUI.Gallery/GalleryCatalog.cs)已经按 14 个类别收录了 **104 个示例页**。安装 .NET 8 SDK 后，你就可以在仓库根目录运行下面的命令。

```powershell
dotnet run --project samples/Avalonia.WinUI.Gallery -c Release
```

画廊启动后，你可以按 `Ctrl + F` 搜索控件，调整示例中的参数，再展开 **Source code** 查看代码。你还可以在 **Settings** 中切换浅色、深色和高对比度主题，或启用紧凑布局。

<details>
<summary>画廊首页截图</summary>

![画廊首页展示了控件分类、搜索框和最近新增或更新的示例。](assets/readme/gallery.png)

</details>

## 控件与主题

加载主题后，现有的 Avalonia 按钮、输入框和列表会自动采用新样式。你还可以在 AXAML 中使用以下扩展控件。

| 使用指南 | 相关控件 |
| --- | --- |
| [页面导航](CONTROL-GUIDE.md#如何保存和恢复页面)　[双栏布局](CONTROL-GUIDE.md#如何使用固定表头和自适应窗格) | `NavigationView` `Frame` `TabView` `TwoPaneView` |
| [搜索建议](CONTROL-GUIDE.md#应用如何处理下拉选择和搜索建议)　[日期选择](CONTROL-GUIDE.md#如何使用日历和日期选择器) | `AutoSuggestBox` `NumberBox` `CalendarView` `DatePicker` |
| [列表选择](CONTROL-GUIDE.md#如何使用列表和网格)　[集合动画](CONTROL-GUIDE.md#如何为集合变化添加动画) | `ListView` `GridView` `TreeView` `TableView` `Chart` |
| [浮窗定位](CONTROL-GUIDE.md#如何定位浮窗和菜单)　[显示通知](CONTROL-GUIDE.md#如何显示通知和树形数据) | `ContentDialog` `Flyout` `TeachingTip` `InfoBar` |
| [窗口背景](CONTROL-GUIDE.md#如何使用标题栏和窗口背景)　[命令栏](CONTROL-GUIDE.md#如何控制命令栏的标签和菜单) | `TitleBar` `CommandBar` `MenuBar` `MenuFlyout` |
| [播放控制](CONTROL-GUIDE.md#如何自定义播放栏和富文本框)　[地图示例](CONTROL-GUIDE.md#如何运行浏览器和地图示例) | `MediaPlayerElement` `MapControl` `WebView2` |

## 安装与配置

**Avalonia.WinUI 2.0.0** 面向 **.NET 8**，并且使用了 **Avalonia 11.3.20**。

如果你的应用已经使用了原来的包，请先查看[项目改名后的迁移说明](changelogs/2.0.0.md#迁移现有应用)。

### 安装本地 NuGet 包

你可以从 [GitHub Release](https://github.com/dlqw/Avalonia.WinUI/releases/tag/v2.0.0) 下载 [Avalonia.WinUI.2.0.0.nupkg](https://github.com/dlqw/Avalonia.WinUI/releases/download/v2.0.0/Avalonia.WinUI.2.0.0.nupkg)。如果你已经下载了这个包，请在包所在的目录中用 PowerShell 运行下面的命令。已经注册过该目录的用户可以直接安装控件库。

```powershell
dotnet nuget add source "$PWD" --name Avalonia-WinUI-Local
```

如果你希望从源码构建，我们将先在仓库根目录用 PowerShell 打包，再把输出目录注册为本地包源。已经注册过该目录的用户只需运行第一条命令。

```powershell
dotnet pack src/Avalonia.WinUI -c Release -o artifacts/packages
dotnet nuget add source "$PWD/artifacts/packages" --name Avalonia-WinUI-Local
```

接下来，我们将在 Avalonia 应用的项目目录中安装控件库。

```powershell
dotnet add package Avalonia.WinUI --version 2.0.0
```

### 加载主题

你需要先在 `App.axaml` 的根元素上声明 `winui` 命名空间。因为 `WinUITheme` 已经包含了 `FluentTheme`，所以你可以直接替换原来的主题，并保留项目原有的 `x:Class` 和其他样式。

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

页面声明了相同的 `winui` 命名空间后，你就可以使用[控件指南](CONTROL-GUIDE.md)中的 AXAML 示例。

## 平台与依赖

控件库采用了 Avalonia 的属性、布局和路由事件机制，部分 API 与 Windows App SDK 存在差异。系统字体、图标和窗口材质的显示效果会随运行环境变化。

- [网页示例](CONTROL-GUIDE.md#如何运行浏览器和地图示例)会在 Windows 上使用 Microsoft Edge WebView2 运行时。
- [媒体播放](CONTROL-GUIDE.md#如何自定义播放栏和富文本框)需要 LibVLC。Windows 版画廊已经包含了 LibVLC，其他系统上的画廊会使用本机安装的版本。

## 版权与许可

Copyright (c) 2026 rdququ

[rdququ](https://github.com/dlqw) 已经采用 [MIT 许可证](LICENSE) 授权本项目的原创代码。分发代码或其重要部分时，你需要保留版权声明和许可全文。

画廊使用了微软的 [WinUI Gallery](https://github.com/microsoft/WinUI-Gallery) 中的部分示例资源。[第三方声明](THIRD-PARTY-NOTICES.md)已经收录了微软的版权声明和许可全文，并且列出了依赖项与素材的授权范围。

本项目一直由社区独立维护，与 Microsoft 和 Avalonia 团队没有官方隶属关系。项目的 MIT 许可证没有授予第三方商标、字体或媒体的额外使用权。
