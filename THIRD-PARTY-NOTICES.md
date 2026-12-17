# 第三方版权与许可声明

## Microsoft WinUI Gallery

画廊已经使用了 [Microsoft WinUI Gallery](https://github.com/microsoft/WinUI-Gallery/tree/4b8855ba14c7c971feefae91abd5d2c86dfd9b5e) 的控件缩略图、首页图片和示例照片，并且参考了其示例布局和文案。本项目的 IconsData.json 中的 1533 组名称和编码均可在[上游图标数据](https://github.com/microsoft/WinUI-Gallery/blob/4b8855ba14c7c971feefae91abd5d2c86dfd9b5e/WinUIGallery/Samples/Iconography/IconsData.json)中找到。下文已经保留了[上游许可证](https://github.com/microsoft/WinUI-Gallery/blob/4b8855ba14c7c971feefae91abd5d2c86dfd9b5e/LICENSE)的全文。

    MIT License

    Copyright (c) Microsoft Corporation. All rights reserved.

    Permission is hereby granted, free of charge, to any person obtaining a copy
    of this software and associated documentation files (the "Software"), to deal
    in the Software without restriction, including without limitation the rights
    to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
    copies of the Software, and to permit persons to whom the Software is
    furnished to do so, subject to the following conditions:

    The above copyright notice and this permission notice shall be included in all
    copies or substantial portions of the Software.

    THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
    IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
    FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
    AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
    LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
    OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
    SOFTWARE

## 控件库和画廊的依赖

| 组件 | 授权范围 |
| --- | --- |
| [Avalonia](https://github.com/AvaloniaUI/Avalonia/blob/main/licence.md) 与 [SkiaSharp](https://github.com/mono/SkiaSharp) | 应用在分发相应的二进制文件时需要保留各自的版权和许可证。原生 Skia 组件还会涉及其第三方声明。 |
| [Natural Earth](https://www.naturalearthdata.com/about/terms-of-use/) | 控件库已经嵌入了 Natural Earth 的陆地矢量数据 `ne_110m_land.geojson`。数据提供者已经将这些数据置于公有领域。 |
| [LibVLCSharp](https://github.com/videolan/libvlcsharp/blob/3.x/LICENSE) 与 [VideoLAN.LibVLC.Windows](https://www.nuget.org/packages/VideoLAN.LibVLC.Windows/3.0.24) | 两个包的元数据都已经标明了 LGPL-2.1-or-later。分发应用时，发布者需要按实际随附的库和插件核对许可证、相应源码的提供方式及用户替换动态库的权利。 |
| [WebView2](https://www.nuget.org/packages/Microsoft.Web.WebView2/1.0.4402.50) | 微软的 SDK 和浏览器运行时各自适用相应的许可条款。控件库没有为这些组件另行授予 MIT 许可。 |

## 图标、字体与媒体

画廊已经使用了 Microsoft 和 GitHub 的标志。使用者需要遵循 [Microsoft 品牌指南](https://www.microsoft.com/en-us/legal/intellectualproperty/trademarks)和 [GitHub 品牌指南](https://github.com/logos)。控件会请求系统安装的 Segoe 字体。项目没有随包分发这些字体文件。

本项目的 MIT 许可证不会改变照片、视频、缩略图和录屏的原有授权。发布者在重新分发画廊或演示视频之前，需要另行确认相关素材的来源和使用范围。
