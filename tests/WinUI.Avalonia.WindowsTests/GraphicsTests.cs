using Avalonia;
using Avalonia.Controls;
using Avalonia.Platform;
using Vortice.Direct3D;
using Vortice.Direct3D11;
using Vortice.DXGI;
using Vortice.Mathematics;
using WinUI.Avalonia.Controls;

namespace WinUI.Avalonia.WindowsTests;

internal static class GraphicsTests
{
    internal static async Task PresentAsync()
    {
        var panel = new SwapChainPanel { Width = 256, Height = 160 };
        var window = new Window { Width = 440, Height = 280, Content = panel,
            ShowInTaskbar = false, ShowActivated = false, Opacity = 0 };
        window.Show();
        Program.ShowWindow(window.TryGetPlatformHandle()!.Handle, 0);
        try
        {
            window.UpdateLayout();
            var size = panel.PixelSize;
            Program.Check(Math.Abs(panel.CompositionScaleX - window.RenderScaling) < 0.01 &&
                          Math.Abs(size.Width - panel.Width * window.RenderScaling) <= 1,
                $"Surface size {size} at {panel.CompositionScaleX:P0}");
            var compositor = panel.Compositor!;
            var gpu = await compositor.TryGetCompositionGpuInterop();
            const string kind = KnownPlatformGraphicsExternalImageHandleTypes.D3D11TextureGlobalSharedHandle;
            if (gpu is not null && gpu.SupportedImageHandleTypes.Contains(kind))
            {
                D3D11.D3D11CreateDevice(IntPtr.Zero, DriverType.Hardware, DeviceCreationFlags.BgraSupport,
                    [FeatureLevel.Level_11_0], out var device, out var context).CheckError();
                using var deviceLifetime = device;
                using var contextLifetime = context;
                using var texture = device.CreateTexture2D(new Texture2DDescription
                {
                    Width = size.Width, Height = size.Height, MipLevels = 1, ArraySize = 1,
                    Format = Format.B8G8R8A8_UNorm, SampleDescription = new SampleDescription(1, 0),
                    Usage = ResourceUsage.Default, BindFlags = BindFlags.ShaderResource | BindFlags.RenderTarget,
                    MiscFlags = ResourceOptionFlags.SharedKeyedMutex
                });
                using var target = device.CreateRenderTargetView(texture);
                using var mutex = texture.QueryInterface<IDXGIKeyedMutex>();
                using var resource = texture.QueryInterface<IDXGIResource>();
                var handle = new PlatformHandle(resource.SharedHandle, kind);
                await using var image = gpu.ImportImage(handle, new PlatformGraphicsExternalImageProperties
                {
                    Width = size.Width, Height = size.Height, TopLeftOrigin = true,
                    Format = PlatformGraphicsExternalImageFormat.B8G8R8A8UNorm
                });
                using var surface = compositor.CreateDrawingSurface();
                panel.SetSwapChain(surface, size);
                try
                {
                    for (int frame = 0; frame < 3; frame++)
                    {
                        mutex.AcquireSync(0, 2000);
                        try
                        {
                            context.ClearRenderTargetView(target, new Color4(frame * 0.3f, 0.6f, 1, 1));
                            context.Flush();
                        }
                        finally { mutex.ReleaseSync(1); }
                        await surface.UpdateWithKeyedMutexAsync(image, 1, 0).WaitAsync(TimeSpan.FromSeconds(4));
                    }
                    Console.WriteLine("PASS Presented three D3D11 shared texture frames");
                }
                finally { panel.SetSwapChain(null); }
            }
            else Console.WriteLine("SKIP D3D11 shared textures are unavailable on this compositor");

            panel.Width = 320;
            window.UpdateLayout();
            panel.Present(frame =>
            {
                Program.Check(frame.Size.Width > size.Width && frame.Size.Height == size.Height, "Back buffer resized");
                System.Runtime.InteropServices.Marshal.WriteInt32(frame.Address, unchecked((int)0xFF257EEF));
            });
            window.Content = null;
            window.UpdateLayout();
            Program.Check(panel.Compositor is null, "Detached SwapChainPanel released its compositor");
        }
        finally { window.Close(); }
    }
}
