# WinUI.Avalonia

WinUI.Avalonia 1.2.0 已经为 Avalonia 11.3.20 提供了 WinUI 风格的主题和控件。你可以在现有的 .NET 8 桌面应用里加载主题，也可以先运行画廊，调整控件的参数并查看对应的 AXAML。

[控件指南](CONTROL-GUIDE.md) · [1.2.0 更新记录](changelogs/1.2.0.md) · [第三方声明](THIRD-PARTY-NOTICES.md)

## 第一次运行画廊

我们将先用支持 `.slnx` 的 .NET SDK 构建项目，再用 .NET 8 运行画廊。Windows 版本的画廊已经引用了 LibVLC。其他系统上的媒体示例会使用本机安装的 LibVLC。

```powershell
dotnet restore WinUI.Avalonia.slnx
dotnet build WinUI.Avalonia.slnx -c Release --no-restore
dotnet test WinUI.Avalonia.slnx -c Release --no-build
dotnet run --project samples/WinUI.Avalonia.Gallery -c Release --no-build
```

画廊打开后，你可以按 `Ctrl + F` 搜索 `ProgressRing`。接下来，你可以在第二个示例里把进度设为 65，再从 `Background color` 中选择 `SeaGreen`。进度环会用绿色显示剩余的部分。你还可以展开 `Source code` 查看示例代码。

画廊会把主题、显示密度、收藏和最近访问的八个示例保存在当前用户的本地应用数据目录中。你可以在 `Settings` 中关闭访问记录或清除历史。

## 如何接入控件库

我们将先在仓库根目录生成本地 NuGet 包，再把输出目录添加到应用的 NuGet 包源中。应用的项目文件将使用下面的包引用。

```powershell
dotnet pack src/WinUI.Avalonia -c Release -o artifacts/packages
```

```xml
<ItemGroup>
  <PackageReference Include="WinUI.Avalonia" Version="1.2.0" />
</ItemGroup>
```

接下来，我们将在 App.axaml 中加载主题。WinUITheme 已经包含了 Avalonia 的 FluentTheme，因此应用只需注册一次主题。

```xml
<Application xmlns="https://github.com/avaloniaui"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             xmlns:winui="https://winui.avalonia"
             x:Class="Demo.App">
  <Application.Styles>
    <winui:WinUITheme />
  </Application.Styles>
</Application>
```

此后，普通的 Button、Slider 和 CheckBox 会使用主题提供的样式。应用将通过 winui 命名空间引用扩展控件。

```xml
<StackPanel xmlns="https://github.com/avaloniaui"
            xmlns:winui="https://winui.avalonia"
            Spacing="12" Margin="24">
  <winui:NumberBox Header="Width" Value="1920" Minimum="1"
                   AcceptsExpression="True" SpinButtonPlacementMode="Inline" />
  <winui:ToggleSwitch IsOn="True" OnContent="Preview" OffContent="Paused" />
  <Button Classes="accent" Content="Save" />
</StackPanel>
```

## 实现范围

| 领域 | 当前实现 |
| --- | --- |
| 样式和布局 | 控件库已经提供了浅色、深色、高对比度和紧凑布局。应用将通过 WinUIThemeVariants.HighContrast 主动选择高对比度。 |
| 数据和图表 | TableView 已经支持行虚拟化、单元格编辑、列排序、调整列宽和冻结列。TableViewSource 已经提供了分组和过滤功能。Chart 已经支持线性轴、分类轴、日期轴以及折线、面积和柱形系列。 |
| 对话框 | ContentDialog.ShowAsync 会接受一个 TopLevel。按钮事件和 Closing 事件会支持取消和异步延迟。 |
| 媒体和相机 | CaptureElement 已经使用 LibVLC 实现了预览和快照。用户启动预览后，画廊才会请求访问摄像头。实际设备支持会受驱动、权限和视频后端影响。 |
| 平台差异 | 这些控件已经采用了 Avalonia 的属性、路由事件和布局机制。Windows 的原生窗口材质、系统字体和图标会受运行环境影响。实验性的表格和图表接口与 Windows App SDK 存在差异。 |

## 版权与归属

Copyright (c) 2026 rdququ

[rdququ](https://github.com/dlqw) 已经采用 [MIT 许可证](LICENSE) 授权本项目的原创代码。你在分发这些代码或其重要部分时，需要保留版权声明和许可全文。

画廊已经参考了微软的 [WinUI Gallery](https://github.com/microsoft/WinUI-Gallery)，并且使用了其中的示例资源。微软保留了这些资源的相关权利。上游的版权声明为 `Copyright (c) Microsoft Corporation. All rights reserved.`。我们已经在[第三方声明](THIRD-PARTY-NOTICES.md)中保留了上游的许可全文，并且列出了依赖项和素材的授权范围。

本项目由社区独立开发和维护，与 Microsoft 和 Avalonia 团队没有官方隶属关系。Microsoft、Windows 和 WinUI 等名称及标志的权利归各自的权利人所有。本项目的 MIT 许可证没有授予第三方商标、字体或媒体的额外使用权。
