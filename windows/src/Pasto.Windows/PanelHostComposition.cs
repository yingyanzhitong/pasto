using System.Numerics;
using System.Runtime.InteropServices;
using global::Windows.System;
using global::Windows.UI.Composition;
using global::Windows.UI.Composition.Desktop;
using WinRT;

namespace Pasto.Windows;

internal sealed class PanelHostComposition : IAsyncDisposable
{
    private DispatcherQueueController? _ownedQueue;
    private Compositor? _compositor;
    private DesktopWindowTarget? _target;
    private SpriteVisual? _visual;
    private CompositionBrush? _active;
    private CompositionColorBrush? _control;
    private CompositionBackdropBrush? _backdrop;
    private CalibratedEffect? _light;
    private CalibratedEffect? _dark;

    private PanelHostComposition() { }

    internal static async Task<PanelHostComposition> AttachAsync(IntPtr window)
    {
        var composition = new PanelHostComposition();
        try
        {
            var noSystemBackdrop = 1;
            var enableHostBackdrop = 1;
            Marshal.ThrowExceptionForHR(DwmSetWindowAttribute(window, 38, ref noSystemBackdrop, sizeof(int)));
            Marshal.ThrowExceptionForHR(DwmSetWindowAttribute(window, 17, ref enableHostBackdrop, sizeof(int)));
            if (DispatcherQueue.GetForCurrentThread() is null)
            {
                // Attach to WPF's existing STA and message loop.
                var options = new DispatcherQueueOptions((uint)Marshal.SizeOf<DispatcherQueueOptions>(), 2, 0);
                Marshal.ThrowExceptionForHR(CreateDispatcherQueueController(options, out var controller));
                try { composition._ownedQueue = MarshalInterface<DispatcherQueueController>.FromAbi(controller); }
                finally { Marshal.Release(controller); }
            }

            var compositor = composition._compositor = new Compositor();
            var interop = compositor.As<ICompositorDesktopInterop>();
            Marshal.ThrowExceptionForHR(interop.CreateDesktopWindowTarget(window, true, out var target));
            try { composition._target = MarshalInterface<DesktopWindowTarget>.FromAbi(target); }
            finally { Marshal.Release(target); }
            composition._visual = compositor.CreateSpriteVisual();
            composition._visual.RelativeSizeAdjustment = Vector2.One;
            composition._target.Root = composition._visual;
            return composition;
        }
        catch
        {
            await composition.DisposeAsync();
            throw;
        }
    }

    internal void UseSolidColor(global::Windows.UI.Color color)
    {
        _control ??= _compositor!.CreateColorBrush(color);
        _control.Color = color;
        UseBrush(_control);
    }

    internal void UseRawBackdrop() => UseBrush(_backdrop ??= _compositor!.CreateHostBackdropBrush());

    internal void UseCalibratedBackdrop(bool dark)
    {
        ref var effect = ref (dark ? ref _dark : ref _light);
        effect ??= CreateEffect(dark);
        UseBrush(effect.Brush);
    }

    private void UseBrush(CompositionBrush brush)
    {
        if (ReferenceEquals(_active, brush)) return;
        _visual!.Brush = brush;
        _active = brush;
    }

    private CalibratedEffect CreateEffect(bool dark)
    {
        const string source = "Desktop";
        var compositor = _compositor!;
        var backdrop = _backdrop ??= compositor.CreateHostBackdropBrush();
        var blur = new CompositionEffectDescription(new("1FEB6D69-2FE6-4AC9-8C58-1D7F93E7A6A5"),
            "BackdropBlur", new CompositionEffectSourceParameter(source),
            [("StandardDeviation", PanelGlassMaterial.BlurDeviation(dark)), ("Optimization", 1U), ("BorderMode", 1U)]);
        var color = new CompositionEffectDescription(new("921F03D6-641C-47DF-852D-B4BB6153AE11"),
            "BackdropTint", blur,
            [("ColorMatrix", PanelGlassMaterial.ColorMatrix(dark)), ("AlphaMode", 1U), ("ClampOutput", true)]);
        var factory = compositor.CreateEffectFactory(color);
        CompositionEffectBrush? brush = null;
        try
        {
            brush = factory.CreateBrush();
            brush.SetSourceParameter(source, backdrop);
            return new(factory, brush);
        }
        catch
        {
            brush?.Dispose();
            factory.Dispose();
            throw;
        }
    }

    public async ValueTask DisposeAsync()
    {
        try
        {
            if (_target is not null) _target.Root = null;
        }
        finally
        {
            _active = null;
            _visual?.Dispose();
            _light?.Dispose();
            _dark?.Dispose();
            _backdrop?.Dispose();
            _control?.Dispose();
            _target?.Dispose();
            _compositor?.Dispose();
            if (_ownedQueue is not null) await _ownedQueue.ShutdownQueueAsync();
        }
    }

    private sealed record CalibratedEffect(CompositionEffectFactory Factory, CompositionEffectBrush Brush) : IDisposable
    {
        public void Dispose()
        {
            Brush.Dispose();
            Factory.Dispose();
        }
    }

    [ComImport]
    [Guid("29E691FA-4567-4DCA-B319-D0F207EB6807")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface ICompositorDesktopInterop
    {
        [PreserveSig]
        int CreateDesktopWindowTarget(IntPtr window, [MarshalAs(UnmanagedType.Bool)] bool topmost, out IntPtr target);
    }

    [StructLayout(LayoutKind.Sequential)]
    private readonly record struct DispatcherQueueOptions(uint Size, int ThreadType, int ApartmentType);

    [DllImport("CoreMessaging.dll")]
    private static extern int CreateDispatcherQueueController(DispatcherQueueOptions options, out IntPtr controller);
    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);
}
