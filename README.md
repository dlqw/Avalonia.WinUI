# WinUI.Avalonia

WinUI.Avalonia 已经为 Avalonia 11.3.20 提供了 WinUI 风格的主题和交互控件。图库使用了 .NET 8，并且提供了控件示例及对应的 AXAML 源码。

## 如何运行图库

我们将先使用支持 slnx 的 .NET SDK 构建解决方案，再运行图库。Windows 上的媒体示例已经随图库引用了 LibVLC。其他系统上的媒体播放需要本机已经安装了 LibVLC。

```powershell
dotnet restore WinUI.Avalonia.slnx
dotnet build WinUI.Avalonia.slnx -c Release --no-restore
dotnet test WinUI.Avalonia.slnx -c Release --no-build
dotnet run --project samples/WinUI.Avalonia.Gallery -c Release --no-build
```

我们按下 Ctrl + F 后，焦点会移到搜索框。搜索框会接受控件名和图库内部复制的链接。Alt + 左方向键和 Alt + 右方向键将分别访问上一页和下一页。图库会把主题、显示密度、收藏和最近访问的八个示例保存到当前用户的本地应用数据目录。我们可以在 Settings 中关闭访问记录或清除历史。

## 如何接入控件库

开发时，我们可以在应用的项目文件里引用控件库项目。下面的示例使用了已经在本地生成的 NuGet 包，包源需要指向存放 nupkg 的目录。

```xml
<ItemGroup>
  <PackageReference Include="WinUI.Avalonia" Version="1.1.0-preview.25" />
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
| 媒体和相机 | CaptureElement 已经使用 LibVLC 实现了预览和快照。用户启动预览后，图库才会请求访问摄像头。实际设备支持会受驱动、权限和视频后端影响。 |
| 平台差异 | 这些控件已经采用了 Avalonia 的属性、路由事件和布局机制。Windows 的原生窗口材质、系统字体和图标会受运行环境影响。实验性的表格和图表接口与 Windows App SDK 存在差异。 |

## 应用如何显示联系人头像和编辑数字

应用可以把下面的控件放进已经声明了 winui 命名空间的 StackPanel。第一个控件会显示姓名的首字母和消息数量。展开面板会向上打开，并且数字输入框会把连续乘方按从左到右的顺序计算为 64。

```xml
  <winui:PersonPicture DisplayName="Amari Rivera" BadgeNumber="103" BadgeText="messages" />
  <winui:Expander IsExpanded="True" ExpandDirection="Up" Header="Header">
    <TextBlock Text="Body"/>
  </winui:Expander>
  <winui:NumberBox Text="2^3^2" AcceptsExpression="True" TextAlignment="Right"
                   InputScope="Digits" PreventKeyboardDisplayOnProgrammaticFocus="True" />
```

在跨平台的 net8.0 应用中，应用可以将 PersonPictureContact 赋给 Contact。控件会在联系人更换时取消上一张照片的加载。以 net8.0-windows10.0.19041.0 为目标的应用还可以在 C# 中直接赋入 Windows.ApplicationModel.Contacts.Contact。应用需要自行取得联系人对象。控件库不会枚举通讯录。应用可以参照微软的 [PersonPicture 文档](https://learn.microsoft.com/en-us/windows/windows-app-sdk/api/winrt/microsoft.ui.xaml.controls.personpicture?view=windows-app-sdk-1.8) 来选择头像和徽章的内容。

普通的 Avalonia.Controls.Expander 会使用主题中的展开动画。需要 HeaderTemplateSelector、TemplateSettings 或带类型的展开事件时，应用可以改用 WinUI.Avalonia.Controls.Expander。C# 文件同时引用两个命名空间时需要为同名控件指定别名。

从 1.1.0-preview.25 开始，NumberBox.ValueChanged 的事件参数已经改成了 NumberBoxValueChangedEventArgs。升级后，应用需要重新编译，并且显式声明参数类型的处理程序需要使用新类型读取 OldValue 和 NewValue。控件会按十位有效数字显示默认格式的结果，应用可以通过 Value 读取原始精度的数值。

## 应用如何处理下拉选择和搜索建议

`ComboBox` 默认会在用户按下回车或点击列表项时提交选择。用户用方向键预览选项后，可以按 Esc 放弃这次预览。应用如果需要实时预览字体，可以把 [SelectionChangedTrigger](https://learn.microsoft.com/en-us/windows/windows-app-sdk/api/winrt/microsoft.ui.xaml.controls.combobox.selectionchangedtrigger?view=windows-app-sdk-1.8) 设置为 `Always`。

`AutoSuggestBox.TextChanged` 会在最后一次文本变化后的 150 毫秒左右通知应用。处理程序可以通过 `Reason` 区分输入、选择建议和程序赋值。因为异步查询可能乱序返回，所以应用在写回结果前需要调用 [CheckCurrent()](https://learn.microsoft.com/en-us/windows/windows-app-sdk/api/winrt/microsoft.ui.xaml.controls.autosuggestboxtextchangedeventargs.checkcurrent?view=windows-app-sdk-1.8)。本地筛选可以继续订阅即时事件 `SuggestionTextChanged`。应用在迁移旧版的 `TextChanged` 处理程序时需要重新编译。

```xml
<winui:AutoSuggestBox PlaceholderText="Find a city"
                      MaxSuggestionListHeight="160"
                      UpdateTextOnSelect="False"
                      winui:AutoSuggestBoxHelper.KeepInteriorCornersSquare="True" />
```

应用关闭 `UpdateTextOnSelect` 后，输入框会保留用户键入的内容。`QuerySubmitted` 的 `ChosenSuggestion` 会提供用户实际选中的对象。应用如果要通过 `TextBoxStyle` 调整字号，可以让 `ControlTheme` 基于现有的 Avalonia `TextBox` 主题，这样输入框将会保留原有模板。

## 如何保存和恢复页面

应用可以用 `SourcePageType` 指定首页。我们接下来先用 `Navigate` 打开详情页，再把 [Frame 的导航状态](https://learn.microsoft.com/en-us/windows/windows-app-sdk/api/winrt/microsoft.ui.xaml.controls.frame.getnavigationstate?view=windows-app-sdk-1.8)保存到应用自己的存储中。`HomePage` 和 `DetailPage` 都需要继承 `WinUI.Avalonia.Controls.Page`，并且需要有公开的无参数构造函数。

```csharp
using W = WinUI.Avalonia.Controls;

var pages = new W.Frame { SourcePageType = typeof(HomePage), CacheSize = 4 };
pages.Navigate(typeof(DetailPage), 42, new W.SlideNavigationTransitionInfo
{
    Effect = W.SlideNavigationTransitionEffect.FromRight
});
var state = pages.GetNavigationState();

var restored = new W.Frame();
restored.SetNavigationState(state, suppressNavigate: true);
if (restored.CanGoBack) restored.GoBack();
```

应用只能从受信任的本地存储中恢复状态，因为恢复操作将会创建已加载程序集里的页面实例。应用应当把可保存的参数限制在字符串、布尔值、字符、受支持的数字类型和 Guid 范围内。状态会记录页面类型的全名，所以应用在重命名类型后需要迁移旧记录。应用不能用这项功能保存任意控件实例、动画对象或者页面内部的编辑状态。

页面可以在 `OnNavigatingFrom` 中取消离开。取消后，用户仍然可以再次返回。应用可以通过 [NavigationCacheMode](https://learn.microsoft.com/en-us/windows/windows-app-sdk/api/winrt/microsoft.ui.xaml.controls.page.navigationcachemode?view=windows-app-sdk-1.8) 选择缓存策略。`Enabled` 会占用缓存名额，`Required` 会保留页面实例，`Disabled` 会在再次访问时创建新实例。图库的[页面切换示例](samples/WinUI.Avalonia.Gallery/GalleryTilePage.cs)已经使用了独立的首页和详情页类型。

## 如何控制换行和间距

`WrapPanel` 会在换行时保留两侧的内边距，并且会跳过折叠的控件。应用把 `ItemsStretch` 设为 `Last` 后，最后一个可见控件会获得当前行的剩余空间。若应用同时引用了 Avalonia 和本库的控件命名空间，C# 代码需要为同名类型设置别名。

```xml
<winui:WrapPanel Padding="12" ItemSpacing="8" LineSpacing="6" ItemsStretch="Last">
  <Button Content="Preview" />
  <TextBlock Text="Selected page" />
</winui:WrapPanel>
```

[VariableSizedWrapGrid](https://learn.microsoft.com/en-us/windows/windows-app-sdk/api/winrt/microsoft.ui.xaml.controls.variablesizedwrapgrid?view=windows-app-sdk-1.8) 会从第一项测量未指定的单元格尺寸。以前依赖固定默认宽度或高度的应用可以将 `ItemWidth` 或 `ItemHeight` 显式设置为 100。若应用需要显示超出固定行数的所有项目，应用应当在网格的延伸方向上提供滚动空间。

## 如何使用滑块和提示窗

我们可以将 `winui:Slider` 的数值绑定到音量属性。用户拖动手柄时，`IntermediateValue` 会跟随指针位置，`Value` 会按指定的间隔取值。用户松开手柄时，两个值会重新一致。程序直接设置 `Value` 时，控件只会将数值限制在允许的范围内。

```xml
<winui:Slider Header="Volume" Width="280" Minimum="0" Maximum="100"
              Value="40" StepFrequency="5" TickFrequency="20"
              TickPlacement="Outside" SnapsTo="StepValues" SmallChange="1" />
```

在这个示例中，用户拖动手柄时，音量会按 5 为单位变化。方向键每次会调整 1，轨道两侧每隔 20 会显示一个刻度。我们将 `SnapsTo` 设置为 `Ticks` 后，拖动和方向键都会使用刻度间距。应用可以通过 `ThumbToolTipValueConverter` 自定义提示文字，也可以将 `IsThumbToolTipEnabled` 设置为 `False` 来隐藏提示。

```xml
<Button Content="Preview" winui:ToolTipService.InitialShowDelay="400"
        winui:ToolTipService.ShowDuration="5000">
  <winui:ToolTipService.ToolTip>
    <winui:ToolTip Placement="Bottom" VerticalOffset="4">Open preview</winui:ToolTip>
  </winui:ToolTipService.ToolTip>
</Button>
```

应用可以给 `ToolTip` 指定 `PlacementTarget`。此时，`PlacementRect` 会使用该目标的局部坐标。控件打开和关闭后会分别触发 `Opened` 和 `Closed` 事件。应用可以通过 `IsOpen` 绑定来控制显示状态。

从 1.1.0-preview.22 起，默认的颜色选择器会使用 `ColorPickerSlider`。色相会使用角度，其他通道会使用百分比。独立使用的 `ColorSlider` 仍然会使用 0 到 1 的范围。程序如果同时导入了两个控件命名空间，可以通过 C# 类型别名区分 `Slider` 和 `TickPlacement`。

## 如何使用开关和密码框

用户拖动开关时，滑块将会跟随指针移动。用户松开指针时，控件将会根据滑块是否越过中点来确定最终状态。用户可以在拖动时按 Escape 取消操作。应用可以绑定双向属性 `IsOn`，也可以订阅 `Toggled` 事件。

```xml
<winui:ToggleSwitch Header="Wi-Fi" IsOn="{Binding Connected}"
                    OnContent="Connected" OffContent="Disconnected" />
<winui:PasswordBox Header="Password" PlaceholderText="Enter a password"
                   PasswordRevealMode="Peek" MaxLength="64" />
```

密码框默认使用了 `Peek` 模式。用户在当前焦点内从空框开始输入后，可以按住显示按钮或 Alt + F8 查看内容。控件将会在松开按键或失去焦点时恢复遮罩。预填的内容不会触发这个按钮。应用显式选择 `Visible` 时，控件将会持续显示明文。应用可以使用 `Hidden` 禁止临时显示。

密码框已经将粘贴入口统一到了 `PasteFromClipboard()` 方法。应用可以在 `Paste` 事件中设置 `Handled` 来取消操作。控件已经限制了剪贴板导出、输入法周围文本和自动化值的读取。但是应用代码仍然可以通过 `Password`、`Text` 和更改事件读取明文，所以应用不应把这些值写入日志。

## 如何使用多栏文字和文字选区

我们将先通过 `winui:TextBlock` 设置预览的行数上限，再通过 `OverflowContentTarget` 把富文本的剩余内容交给下一栏。下面的示例沿用了上面的命名空间，并且使用了 Avalonia 的 `Run`。应用使用编译绑定时需要为根元素声明数据类型，也可以通过下面的元素名称直接引用下一栏。

```xml
<StackPanel Spacing="12">
  <winui:TextBlock Text="First line and a second line" TextWrapping="Wrap"
                   MaxLines="2" TextTrimming="WordEllipsis" IsTextSelectionEnabled="True" />
  <winui:RichTextBlock MaxLines="1" Width="136" HorizontalAlignment="Left"
                       OverflowContentTarget="{Binding #NextColumn}">
    <winui:Paragraph>
      <Run Text="First paragraph. " FontWeight="Bold" />
      <Run Text="The next column continues this sentence." />
    </winui:Paragraph>
  </winui:RichTextBlock>
  <winui:RichTextBlockOverflow x:Name="NextColumn" />
</StackPanel>
```

窗口宽度发生变化时，各栏会重新测量同一份文档。应用可以通过 `IsTextTrimmedChanged` 判断预览是否发生了截断，通过 `HasOverflowContent` 判断当前栏是否还有剩余内容。用户拖选文字后，应用可以通过 `SelectedText` 获取选区内容。应用使用 `Select` 方法时需要传入属于同一份文档的两个 `TextPointer`。因为指针偏移还会计入段落和行内元素的边界，所以应用不能直接把它当作字符串的下标。

本版的 `RichTextBlock` 和 `RichTextBlockOverflow` 已经改为继承控件库的 `TextBlock`。旧版使用 `SelectableTextBlock` 强制转换或整数选区的应用需要改用文字指针。应用同时导入两个控件命名空间时，可以通过 `using W = WinUI.Avalonia.Controls;` 区分 `W.TextBlock` 和 `Avalonia.Controls.TextBlock`。

## 如何自定义播放栏和富文本框

MediaPlayerElement 已经采用了原生 WinUI 的默认设置。应用需要将 AreTransportControlsEnabled 设为 True 才会显示播放栏。应用可以分别设置按钮的可见性和可用性。窄窗口会将部分命令放进更多菜单。应用设置的 IsCompact 会在窗口缩放时保留。

```xml
<winui:MediaPlayerElement Source="sample.mp4" AreTransportControlsEnabled="True">
  <winui:MediaPlayerElement.TransportControls>
    <winui:MediaTransportControls IsRepeatButtonVisible="True" IsRepeatEnabled="True"
                                  IsPlaybackRateButtonVisible="True" IsPlaybackRateEnabled="True"/>
  </winui:MediaPlayerElement.TransportControls>
</winui:MediaPlayerElement>
```

应用可以使用 SetMediaPlayer 切换外部播放器，并且需要自行释放传入的实例。传入 null 后，控件会创建一个新的播放器。应用如果直接使用内置播放器，也需要在页面永久关闭时调用 MediaPlayer.Dispose。图库已经在切换页面后释放了两个示例播放器。媒体文件需要本机路径或可访问的媒体地址。用户点击投屏按钮后，LibVLC 才会查找附近的播放设备。

RichEditBox 的 Document 和 TextDocument 会指向同一份文档。用户输入和粘贴时，编辑器会检查 MaxLength。应用通过 Document.SetText 写入文字时，可以使用 TextSetOptions.CheckTextLimit 来启用长度检查。编辑器会在剪贴板中同时写入普通文本和 RTF。应用可以将 ClipboardCopyFormat 设为 PlainText 来限制复制格式。

系统输入法适配器可以通过 ReportCandidateWindowBounds 报告候选窗口的真实位置。没有提供窗口矩形的平台只能根据光标调整候选窗口的建议位置。拼写检查会使用 Windows 上已安装的词典。其他平台可以实现 ITextProofreader。彩色符号的显示会受可用字体和渲染后端影响。数学模式已经支持了常用的符号、上下标和部分 MathML 结构。分数和根式目前会以线性形式显示。

## 如何处理浮窗和标签的关闭请求

用户按下 TeachingTip 的操作按钮后，控件会触发 ActionButtonClick。应用需要自行决定何时将 IsOpen 设为 false。应用还可以在 Closing 事件中设置 Cancel，或在异步操作之前调用 GetDeferral。下面的示例会在保存完成后释放延迟对象。因为保存可能失败，所以应用会在失败时保留提示。

```csharp
tip.Closing += async (_, e) =>
{
    using var deferral = e.GetDeferral();
    e.Cancel = !await TrySaveAsync();
};
```

TabView 会先触发 TabCloseRequested，然后对应的 TabViewItem 会触发 CloseRequested。应用需要在决定关闭时从集合中移除该项。对于可修改的列表，应用可以调用 `tabs.RemoveTab(e.Tab)`。如果应用已经绑定了 TabItemsSource，那么事件参数的 Item 会保留原始数据对象，Tab 会指向容器。用户可以在[标签示例](samples/WinUI.Avalonia.Gallery/GalleryReferenceSamples.BasicMore.cs)中尝试拖动、重新排序和分离窗口。

至于导航控件，应用可以通过 NavigationView.ContainerFromMenuItem 查询子项的容器。应用在 Expanding 事件中填充子菜单后，顶部导航与折叠侧栏会在浮窗中显示子项。用户选中子项后，父项的 IsChildSelected 会保留选中状态。

## 如何显示通知和树形数据

InfoBar 的初始状态已经与原生控件保持一致。应用在需要显示消息时，将 IsOpen 设为 true。控件会根据标题、正文和操作按钮的实际尺寸选择横向或纵向布局。关闭时，控件会立即停止接收鼠标输入，并且会在淡出动画结束后释放空间。

应用可以通过 TreeView 的 RootNodes 添加节点。因为一个节点只能属于一个父项，所以应用需要先从旧集合中移除节点，然后再将它加入新集合。下面的示例已经启用了多选和拖放。

```csharp
var tree = new WinUI.Avalonia.Controls.TreeView
{
    SelectionMode = TreeViewSelectionMode.Multiple,
    CanDragItems = true,
    CanReorderItems = true,
    AllowDrop = true
};
var work = new TreeViewNode { Content = "Work" };
work.Children.Add(new TreeViewNode { Content = "Report.docx" });
tree.RootNodes.Add(work);
tree.Expand(work);
```

至于需要延迟加载的分支，应用可以将节点的 HasUnrealizedChildren 设为 true。用户展开分支后，应用将在 Expanding 事件中填充 Children，并且会在加载完成后清除该标志。[树形控件的图库示例](samples/WinUI.Avalonia.Gallery/GalleryReferenceSamples.Collections.cs)还演示了如何绑定分层数据和选择模板。

## 如何使用列表和网格

ListView 和 GridView 已经共用了 ListViewBase 的选择、拖动与加载逻辑。应用将 SelectionMode 设为 Multiple 后，用户可以逐项切换选择状态。Extended 模式会使用 Shift 扩展选择范围，并且会使用 Ctrl 单独切换项目。应用可以通过 SelectedRanges 读取连续的选择区间。应用如果要允许用户在列表内重新排序，就需要同时启用 CanReorderItems 和 AllowDrop，并且提供能修改顺序的数据源。[图库的列表示例](samples/WinUI.Avalonia.Gallery/GalleryReferenceSamples.ListActions.cs)还展示了跨列表的拖放操作。

ListView 和 GridView 已经分别采用了 ItemsStackPanel 和 ItemsWrapGrid。我们将列表放进高度有限的区域后，面板就会按可见范围创建项目容器。CacheLength 的单位是视口长度，默认值为 4，设置为 0 后将关闭额外的预取。图库的 ListView 和 GridView 页面已经提供了十万项数据的示例。我们可以跳转到索引 50000 或末项，并且可以查看 FirstVisibleIndex、LastVisibleIndex 和实际的活动容器数量。

```xml
<winui:GridView Height="216" ItemsSource="{Binding Photos}">
  <winui:GridView.ItemsPanel>
    <ItemsPanelTemplate>
      <winui:ItemsWrapGrid Orientation="Horizontal" ItemWidth="88"
                           ItemHeight="72" CacheLength="4" />
    </ItemsPanelTemplate>
  </winui:GridView.ItemsPanel>
</winui:GridView>
```

从 1.1.0-preview.20 起，两个面板已经改为继承 VirtualizingItemsPanel。如果应用曾经将它们强制转换成 Avalonia 的 VirtualizingStackPanel 或 WrapPanel，开发者需要改用相应的 WinUI.Avalonia 面板类型并重新编译。独立声明的 ItemsWrapGrid 默认会按列排列，上面的示例显式设置了横向排列。WinUI 和 Avalonia 的缓存调度时机有所不同，因此应用不应依赖初始化时的固定容器数量。

### 分栏布局和滚动锚点

应用现在可以通过 `winui:SplitView` 控制窗格的位置和显示模式。下面的示例将会在窗格收起时保留 48 个逻辑像素。用户点击覆盖区域或按下 Esc 时，应用可以在 PaneClosing 事件中设置 Cancel 来阻止关闭。如果应用直接将 IsPaneOpen 设为 false，控件将会执行这次赋值。Avalonia 自带的 SplitView 仍然可以通过原有的 XML 命名空间使用。

```xml
<winui:SplitView DisplayMode="CompactOverlay" IsPaneOpen="{Binding PaneOpen}"
                 OpenPaneLength="280" CompactPaneLength="48" LightDismissOverlayMode="On">
  <winui:SplitView.Pane>
    <Button Content="Menu" />
  </winui:SplitView.Pane>
  <winui:ItemsRepeaterScrollHost VerticalAnchorRatio="0.5">
    <winui:ScrollViewer>
      <winui:ItemsRepeater ItemsSource="{Binding Entries}" />
    </winui:ScrollViewer>
  </winui:ItemsRepeaterScrollHost>
</winui:SplitView>
```

ItemsRepeaterScrollHost 已经支持显式传入 WinUI.Avalonia 的 ScrollViewer。直接放入 ItemsRepeater 时，宿主也会自动创建滚动视图。HorizontalAnchorRatio 和 VerticalAnchorRatio 分别指定了视口内的水平和垂直锚点位置。应用可以通过 CurrentAnchor 读取当前锚定的项目容器。图库的 ItemsRepeater 示例已经提供了锚点位置选项和当前索引。

从 1.1.0-preview.21 起，UniformGridLayout 将默认根据首项测量单元格的尺寸，行距和列距默认为 0。应用如果要保留原先的默认外观，可以将 MinItemWidth 和 MinItemHeight 分别设置为 160 和 80，将 MinColumnSpacing 和 MinRowSpacing 都设置为 8，并且将 ItemsStretch 设置为 Fill。末行的对齐方式会按照该行实际的项目数量计算。

ItemsRepeater 和 ItemsView 使用 UniformGridLayout 时，会按照可见区域和缓存范围创建项目容器。我们将 ItemsRepeater 放在高度有限的 ItemsRepeaterScrollHost 中，就能让长列表按需创建容器。应用调用 ItemsView.StartBringItemIntoView 时，可以将 BringIntoViewOptions.VerticalAlignmentRatio 设为 0，让目标项目尽量靠近窗口顶部。

## 如何运行浏览器和地图示例

在 Windows 上，WebView2 会使用已安装的 [Microsoft Edge WebView2 运行时](https://developer.microsoft.com/microsoft-edge/webview2/)。应用的入口线程需要使用 STA，并且应用清单可以参考[图库的清单](samples/WinUI.Avalonia.Gallery/app.manifest)。图库会在用户点击示例中的按钮后打开本地网页。应用在永久关闭浏览器时应当调用 Close。下面的测试会在 Windows 上创建隐藏窗口，并且会验证导航历史、脚本执行、网页消息和缩放。它还会核对浅色和深色主题下 13 个控件的尺寸，并且会检查列表和网格在三种选择模式下的 48 个项目容器的位置、尺寸、选中状态和可用状态。参考尺寸来自 Windows App SDK 2.7.2 的原生控件，采集时系统的缩放比例为 125%。

```powershell
dotnet run --project tests/WinUI.Avalonia.WindowsTests -c Release --no-build
```

MapControl 默认会使用随控件库提供的 [Natural Earth 5.1.2 陆地轮廓](https://github.com/nvkelso/natural-earth-vector/blob/v5.1.2/geojson/ne_110m_land.geojson)。该数据集的比例尺为一亿一千万分之一，Natural Earth 已经将其[放入公有领域](https://www.naturalearthdata.com/about/terms-of-use/)。应用设置 MapServiceToken 后，控件会向 Azure Maps 请求[地图署名](https://learn.microsoft.com/en-us/rest/api/maps/render/get-map-attribution)和[地图图块](https://learn.microsoft.com/en-us/rest/api/maps/render/get-map-tile)。应用可通过 MapServiceErrorOccurred 事件接收服务错误。图库没有内置服务密钥。

## 如何使用日历和日期选择器

应用可以通过 CalendarView.SetDisplayDate 切换显示的日期，并且可以通过 SelectedDates 读取当前选择。CalendarView、CalendarDatePicker 和 DatePicker 已经共用了 CalendarIdentifier 和 Language 设置。控件会根据日历计算当月的天数，并且会在选中的日期发生变化时更新显示。

```xml
<winui:CalendarView CalendarIdentifier="GregorianCalendar" Language="zh-CN"
                    FirstDayOfWeek="Monday" NumberOfWeeksInView="6" />
<winui:CalendarDatePicker PlaceholderText="请选择日期"
                          DateFormat="{}{year.full}-{month.integer(2)}-{day.integer(2)}" />
<winui:DatePicker CalendarIdentifier="HebrewCalendar" Language="he-IL" />
<winui:TimePicker ClockIdentifier="12HourClock" MinuteIncrement="7" Language="zh-CN" />
```

我们可以在日历中使用方向键移动焦点，也可以使用 Page Up 和 Page Down 翻页。Ctrl 和向上方向键会切换到年份或年代视图，Ctrl 和向下方向键会返回下一层。应用可以在 CalendarViewDayItemChanging 事件中禁用日期或设置色条。[预约示例](samples/WinUI.Avalonia.Gallery/GalleryReferenceSamples.More.cs)已经演示了通过 RegisterUpdateCallback 分阶段更新日期格的方法。

## 如何使用标题栏和窗口背景

应用可以将 TitleBar.IsDragRegion 附加属性设为 True，让用户从指定元素拖动窗口。应用将它设为 False 后，该元素会保留指针事件。AutoRefreshDragRegions 已经默认开启了。应用关闭这项设置后，可以在动态添加子控件后调用 RecomputeDragRegions。

图库的窗口示例已经接入了 MicaController 和 DesktopAcrylicController。应用可以通过 AddSystemBackdropTarget 关联窗口。应用调用 RemoveSystemBackdropTarget 或释放控制器后，窗口会恢复原有的背景和透明度设置。我们可以通过 SystemBackdrop.GetStatus 读取实际的透明度级别和回退原因。在当前使用的 Windows 桌面合成接口上，AcrylicThin 会回退到标准亚克力材质。

## 如何使用浮窗、滚动和图形控件

应用可以将 DatePickerFlyout、TimePickerFlyout、ListPickerFlyout 或 PickerFlyout 绑定到按钮的 Flyout 属性。应用也可以调用 ShowAtAsync。日期、时间和列表选择器会在用户确认后返回所选值，在取消时返回空值。自定义选择器会返回布尔值。自定义内容的编辑状态由应用管理，图库的[时长示例](samples/WinUI.Avalonia.Gallery/ExtendedSamples.PickerFlyouts.cs)已经展示了如何在再次打开时恢复上一次确认的值。

ScrollView 已经继承了 ScrollPresenter 的滚动和缩放功能。应用可以将固定位置或等距位置添加到 HorizontalSnapPoints、VerticalSnapPoints 和 ZoomSnapPoints。ScrollTo 和 ScrollBy 会使用缩放后的偏移量，并且会返回可与 ScrollCompleted 事件对应的编号。原有的 ScrollToAsync 和 ScrollByAsync 会继续使用 Avalonia 的内容坐标。

SwapChainPanel 和 SwapChainBackgroundPanel 会将应用画面绘制在子控件的下方。应用可以通过 Present 写入软件帧，也可以通过 SetSwapChain 传入 Avalonia 的 CompositionSurface。Windows 的[图形测试](tests/WinUI.Avalonia.WindowsTests/GraphicsTests.cs)已经演示了如何导入 Direct3D 11 的共享纹理。输入事件会先由 Avalonia 在界面线程采集，再由工作线程读取。应用不能直接传入 WinRT 的交换链指针。

## 如何使用固定表头和自适应窗格

我们可以将表头和内容分别放进 `winui:ScrollViewer`。控件会让顶端的表头跟随水平滚动，让左侧的表头跟随垂直滚动，并且会让左上角的内容保持固定。

```xml
<winui:ScrollViewer Width="320" Height="200" HorizontalScrollBarVisibility="Auto" ZoomMode="Enabled">
  <winui:ScrollViewer.TopHeader><TextBlock Text="Monday" Width="600" Height="36" /></winui:ScrollViewer.TopHeader>
  <winui:ScrollViewer.LeftHeader><TextBlock Text="09:00" Width="60" Height="400" /></winui:ScrollViewer.LeftHeader>
  <winui:ScrollViewer.TopLeftHeader><TextBlock Text="Time" /></winui:ScrollViewer.TopLeftHeader>
  <Border Width="600" Height="400"><TextBlock Text="Planning" /></Border>
</winui:ScrollViewer>
```

`ChangeView(90, 80, 2, true)` 会把视图放大到两倍，并且会按缩放后的逻辑像素设置水平偏移和垂直偏移。我们可以在 `ViewChanged` 事件的 `IsIntermediate` 为假时读取最终位置。因为 Avalonia 也提供了同名类型，所以同时导入两个命名空间的 C# 文件可以用 `using W = WinUI.Avalonia.Controls;` 和 `new W.ScrollViewer()` 指定控件。此次更新已经把 `ScrollMode.Disabled` 和 `ScrollMode.Enabled` 的数值分别调整为 0 和 1。保存了旧枚举数值的应用需要按成员名迁移。

`TwoPaneView` 已经为横向和纵向排列分别提供了 `TwoPaneViewWideModeConfiguration` 和 `TwoPaneViewTallModeConfiguration`。旧代码给这两个配置赋值时需要换用对应的枚举。控件会先检查宽度是否超过横向阈值，再检查高度是否超过纵向阈值。第一个窗格的默认长度已经改为自动测量。应用若要等分空间，可以将 `Pane1Length` 和 `Pane2Length` 都设为 `*`。

`RatingControl` 已经支持通过 `ItemInfo` 设置 `RatingItemFontInfo` 或 `RatingItemImageInfo`。当用户提交评分时，控件会触发 `ValueChanged`。程序直接赋值时，应用可以通过 `ValueProperty` 的属性通知观察变化。

## 如何选择分组条目

图库的 ItemsRepeater 页面已经提供了分组选择示例。用户按住 Shift 再点击另一个条目时，示例会从锚点开始选择连续的条目。组内只选中一部分条目时，`IsSelected` 会返回空值，复选框会显示短横线。

```csharp
var groups = new[] { new[] { "Apple", "Pear" }, new[] { "Carrot", "Peas" } };
var selection = new W.SelectionModel { Source = groups };
selection.SetAnchorIndex(0, 1);
selection.SelectRangeFromAnchorTo(W.IndexPath.CreateFrom(1, 0));
```

示例已经选中了 Pear 和 Carrot。应用在每次收到 `SelectionChanged` 事件后应当重新读取 `SelectedItems` 和 `SelectedIndices`。旧视图在选区变化后会失效。应用在使用自定义树形数据时可以处理 `ChildrenRequested` 事件，并且在回调期间读取 `Source` 和 `SourceIndex`，再将子集合赋给 `Children`。

## 如何为集合变化添加动画

应用将 `ItemsRepeater` 或 `ItemsView` 的 `ItemTransitionProvider` 设置为 `LinedFlowLayoutItemCollectionTransitionProvider` 后，控件会为可见条目播放入场、移动和退场动画。图库的照片示例已经使用 `ObservableCollection.Move` 更新了排序结果，所以控件可以保留移动前的位置。

```xml
<winui:ItemsRepeater ItemsSource="{Binding Photos}">
  <winui:ItemsRepeater.ItemTransitionProvider>
    <winui:LinedFlowLayoutItemCollectionTransitionProvider />
  </winui:ItemsRepeater.ItemTransitionProvider>
</winui:ItemsRepeater>
```

应用也可以继承 `ItemCollectionTransitionProvider`，并且重写 `ShouldAnimateCore` 和 `StartTransitions`。自定义动画在开始时需要调用 `Start()`，在结束时需要调用返回对象的 `Complete()`。提供程序会自动通知未启动的过渡已经完成。

## 如何检查窗口的渲染方式

在 Windows 11 上，图库主窗口会优先使用低延迟的 DXGI 交换链。当设备不支持这种模式时，Avalonia 会按顺序尝试系统合成、DirectComposition 和重定向表面。用户运行图库时可以传入 `--system-composition` 使用 Avalonia 的默认顺序。独立启动的 `--backdrop-demo` 窗口会使用系统合成。控件库没有更改其他应用的渲染设置。

## 如何控制命令栏的标签和菜单

应用可以将 CommandBar 的 DefaultLabelPosition 设为 Bottom、Right 或 Collapsed。每个按钮的 LabelPosition 默认为 Default，会沿用命令栏的设置。应用可以将单个按钮的 LabelPosition 设为 Collapsed。按钮进入溢出菜单后，菜单仍然会显示标签和快捷键。

~~~xml
<winui:CommandBar DefaultLabelPosition="Right">
  <winui:CommandBar.PrimaryCommands>
    <winui:AppBarButton Icon="Edit" Label="Edit" />
    <winui:AppBarToggleButton Icon="Pin" Label="Pin" />
  </winui:CommandBar.PrimaryCommands>
  <winui:CommandBar.SecondaryCommands>
    <winui:AppBarButton Label="Save" Command="{Binding SaveCommand}">
      <winui:AppBarButton.KeyboardAccelerators>
        <winui:KeyboardAccelerator Key="S" Modifiers="Control" />
      </winui:AppBarButton.KeyboardAccelerators>
    </winui:AppBarButton>
  </winui:CommandBar.SecondaryCommands>
</winui:CommandBar>
~~~

CommandBarFlyout 的标准模式会直接展开菜单。应用将 ShowMode 设为 Transient 后，浮窗会先显示工具栏。用户选择主命令后，浮窗会保持打开。用户选择没有子菜单的次要命令或者按下 Esc 后，浮窗会关闭。图库中的图片示例可以连续缩放图片，也可以反转图片或者重置缩放比例。

## 如何定位浮窗和菜单

控件库的 Flyout、MenuFlyout 和 CommandBarFlyout 现在都继承了 WinUI.Avalonia.Controls.Primitives.FlyoutBase。因为这些控件会使用 WinUI 的定位和显示枚举，所以旧代码需要将 PlacementMode 和 Avalonia.Controls.FlyoutShowMode 改成下面示例中的类型。应用需要同时接受 Avalonia 和本库的浮窗时，可以继续使用 Avalonia.Controls.Primitives.FlyoutBase 作为公共基类。

~~~csharp
using Avalonia;
using Avalonia.Controls;
using W = WinUI.Avalonia.Controls;
using P = WinUI.Avalonia.Controls.Primitives;

static void ShowPreview(Button anchor)
{
    var preview = new W.Flyout { Content = "Preview" };
    preview.ShowAt(anchor, new P.FlyoutShowOptions
    {
        Position = new Point(anchor.Bounds.Width / 2, 0),
        ExclusionRect = new Rect(-12, -12, anchor.Bounds.Width + 24, anchor.Bounds.Height + 24),
        Placement = P.FlyoutPlacementMode.Top,
        ShowMode = P.FlyoutShowMode.Transient
    });
}
~~~

浮窗会按照按钮的本地坐标解释 Position 和 ExclusionRect。应用只设置 ExclusionRect 时，浮窗仍会以按钮边界为准。普通浮窗默认会留在当前窗口内。菜单和浮动命令栏默认会请求独立的弹出窗口。应用可以将 ShouldConstrainToRootBounds 设为 True，让浮窗及其子菜单留在原窗口内。应用可以在 Opened 事件中读取 IsConstrainedToRootBounds，确认平台实际使用的方式。

应用需要直接控制弹出位置时，可以用 winui:Popup 的 PlacementTarget 和 DesiredPlacement 指定目标与方向。当空间不足导致方向翻转时，ActualPlacementChanged 事件会通知应用读取 ActualPlacement。[图库中的示例](samples/WinUI.Avalonia.Gallery/GalleryReferenceSamples.Overlays.cs)已经提供了两个偏移量和全部定位选项。

桌面应用默认会保持静音。应用将 WinUI.Avalonia.ElementSoundPlayer.State 设为 On 后，Windows 将按浮窗的 ElementSoundMode 播放本库生成的短音。应用也可以设置 AudioOutput 来接收双声道 WAV 数据，其他平台需要通过这个回调接入本机的播放器。

## 如何设置分页和翻页

PagerControl 的页码从 1 开始显示，SelectedPageIndex 则从 0 开始计数。DisplayMode 的默认值已经改成了 Auto。当总页数小于 10 时，控件会显示下拉列表。当总页数达到 10 或者应用用 −1 表示总页数未知时，控件会显示输入框。需要页码按钮的应用可以显式选择 ButtonPanel。

~~~xml
<winui:PagerControl NumberOfPages="25" SelectedPageIndex="11" DisplayMode="ButtonPanel" />
<winui:PipsPager NumberOfPages="5" SelectedPageIndex="{Binding #Photos.SelectedIndex, Mode=TwoWay}"
                 PreviousButtonVisibility="VisibleOnPointerOver"
                 NextButtonVisibility="VisibleOnPointerOver" />
<winui:FlipView x:Name="Photos" ItemsSource="{Binding Photos}" />
~~~

PipsPager 会在鼠标悬停时显示箭头，并且会为隐藏的箭头保留位置。Pivot 的 IsLocked 属性会限制用户切换选项卡，应用仍然可以通过 SelectedIndex 切换页面。图库的 Pivot 示例已经演示了邮件筛选和月份循环切换。

## 如何检查画廊的布局

图库的内置程序会按页面导出截图和布局数据。我们可以设置 WINUI_CAPTURE_ROOT 指定输出目录，并且可以用 WINUI_THEME_FILTER 选择 light、dark、narrow 或 contrast。WINUI_ROUTE_FILTER 会接受以逗号分隔的页面标识。默认运行会导出浅色、深色和窄窗口三组截图。我们还可以使用 `--verify-layout` 检查这三组页面和高对比度页面。程序会检查示例、选项和输出是否超出了各自的容器，并且会核对单行文字的右侧和换行正文的底部是否被裁掉。程序发现问题后会报告对应的页面和示例，并且会返回非零退出码。检查会跳过主动省略的文字，也会在滚动区域的边界停止向外检查。

```powershell
dotnet run --project samples/WinUI.Avalonia.Gallery -c Release --no-build -- --catalog-smoke
dotnet run --project samples/WinUI.Avalonia.Gallery -c Release --no-build -- --verify-layout
dotnet run --project samples/WinUI.Avalonia.Gallery -c Release --no-build -- --route-screenshots
```
