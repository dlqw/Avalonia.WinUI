# Avalonia.WinUI 的本地验证

我们会先在仓库根目录编译解决方案，再运行控件测试和画廊检查。Windows 集成测试会使用本机的桌面环境、Direct3D 11 和 WebView2 运行时。

```powershell
dotnet build Avalonia.WinUI.slnx -c Release
dotnet test tests/Avalonia.WinUI.Tests -c Release --no-build
dotnet run --project tests/Avalonia.WinUI.WindowsTests -c Release --no-build
dotnet run --project samples/Avalonia.WinUI.Gallery -c Release --no-build -- --catalog-smoke
dotnet run --project samples/Avalonia.WinUI.Gallery -c Release --no-build -- --verify-gallery
```

Windows 测试会在隐藏窗口中检查导航历史、脚本执行、网页消息和缩放。测试还会核对浅色和深色主题下 13 个控件的尺寸，并检查列表和网格在三种选择模式下的 48 个项目容器。参考尺寸来自 Windows App SDK 2.7.2 的原生控件，采集时系统使用了 125% 的缩放比例。[图形测试](Avalonia.WinUI.WindowsTests/GraphicsTests.cs)还会检查 Direct3D 11 共享纹理的导入。

## 画廊布局

我们可以在环境变量 `WINUI_CAPTURE_ROOT` 中指定输出目录，用 `WINUI_THEME_FILTER` 选择 `light`、`dark`、`narrow` 或 `contrast`，并在 `WINUI_ROUTE_FILTER` 中提供以逗号分隔的页面标识。

```powershell
dotnet run --project samples/Avalonia.WinUI.Gallery -c Release --no-build -- --verify-layout
dotnet run --project samples/Avalonia.WinUI.Gallery -c Release --no-build -- --route-screenshots
```

默认情况下，截图程序会导出浅色、深色和窄窗口三组截图。布局检查还会覆盖高对比度主题。检查程序会报告示例、选项或输出超出容器的情况，也会检查文字是否被裁掉。检查会跳过主动省略的文字，并且会在滚动区域的边界停止向外检查。如果检查失败，程序会输出页面与示例名称，并返回非零退出码。
