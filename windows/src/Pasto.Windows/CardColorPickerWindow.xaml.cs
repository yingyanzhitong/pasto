using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Pasto.Core;

namespace Pasto.Windows;

internal sealed partial class CardColorPickerWindow : Window
{
    private const int WheelSize = 196;
    private const double Radius = WheelSize / 2.0;
    private static readonly Lazy<BitmapSource> WheelBitmap = new(CreateWheel);
    private double _hue;
    private double _saturation;
    private bool _writingControls;

    internal event Action<int?>? ColorChanged;

    internal CardColorPickerWindow(int rgb)
    {
        InitializeComponent();
        WheelImage.Source = WheelBitmap.Value;
        UpdateFromRgb(rgb);
        HexInput.Text = CardAppearanceConverter.SwatchCode(rgb);
        HexInput.TextChanged += (_, _) =>
        {
            if (_writingControls) return;
            var color = ClipboardEntry.ParseColor(HexInput.Text);
            if (color is int typed) UpdateFromRgb(typed);
            ColorChanged?.Invoke(color);
        };
        Brightness.ValueChanged += (_, _) =>
        {
            if (!_writingControls) PublishWheelColor();
        };
        Wheel.MouseLeftButtonDown += (_, args) =>
        {
            Wheel.Focus();
            Wheel.CaptureMouse();
            ChooseColor(args.GetPosition(Wheel));
            args.Handled = true;
        };
        Wheel.MouseMove += (_, args) =>
        {
            if (Wheel.IsMouseCaptured && args.LeftButton == MouseButtonState.Pressed)
                ChooseColor(args.GetPosition(Wheel));
        };
        Wheel.MouseLeftButtonUp += (_, _) => Wheel.ReleaseMouseCapture();
        Wheel.KeyDown += (_, args) =>
        {
            switch (args.Key)
            {
                case Key.Left: _hue -= 1.0 / 360; break;
                case Key.Right: _hue += 1.0 / 360; break;
                case Key.Up: _saturation = Math.Min(1, _saturation + 0.01); break;
                case Key.Down: _saturation = Math.Max(0, _saturation - 0.01); break;
                default: return;
            }
            _hue -= Math.Floor(_hue);
            PublishWheelColor();
            args.Handled = true;
        };
        Loaded += (_, _) =>
        {
            HexInput.Focus();
            HexInput.SelectAll();
        };
    }

    private void UpdateFromRgb(int rgb)
    {
        var color = System.Drawing.Color.FromArgb(rgb | unchecked((int)0xFF000000));
        var max = Math.Max(color.R, Math.Max(color.G, color.B));
        var min = Math.Min(color.R, Math.Min(color.G, color.B));
        if (max != min) _hue = color.GetHue() / 360.0;
        _saturation = max == 0 ? 0 : (max - min) / (double)max;
        _writingControls = true;
        Brightness.Value = max / 255.0;
        _writingControls = false;
        UpdateWheel();
    }

    private void ChooseColor(Point point)
    {
        var (hue, saturation) = WheelCoordinates(point.X - Radius, Radius - point.Y);
        _hue = hue;
        _saturation = Math.Min(1, saturation);
        PublishWheelColor();
    }

    private void PublishWheelColor()
    {
        var color = ToRgb(_hue, _saturation, Brightness.Value);
        _writingControls = true;
        HexInput.Text = CardAppearanceConverter.SwatchCode(color);
        _writingControls = false;
        UpdateWheel();
        ColorChanged?.Invoke(color);
    }

    private void UpdateWheel()
    {
        var angle = _hue * Math.Tau;
        var distance = _saturation * Radius;
        Canvas.SetLeft(WheelCursor, Radius + Math.Cos(angle) * distance - WheelCursor.Width / 2);
        Canvas.SetTop(WheelCursor, Radius - Math.Sin(angle) * distance - WheelCursor.Height / 2);
        WheelShadow.Opacity = 1 - Brightness.Value;
        var brightest = CardAppearanceConverter.SwatchBrush(ToRgb(_hue, _saturation, 1)).Color;
        var range = new LinearGradientBrush(brightest, Colors.Black, 0);
        range.Freeze();
        Brightness.Background = range;
        CurrentColor.Background = CardAppearanceConverter.SwatchBrush(ToRgb(_hue, _saturation, Brightness.Value));
    }

    private static (double Hue, double Saturation) WheelCoordinates(double x, double y)
    {
        var hue = Math.Atan2(y, x) / Math.Tau;
        return (hue - Math.Floor(hue), Math.Sqrt(x * x + y * y) / Radius);
    }

    private static BitmapSource CreateWheel()
    {
        var pixels = new int[WheelSize * WheelSize];
        for (var row = 0; row < WheelSize; row++)
        for (var column = 0; column < WheelSize; column++)
        {
            var (hue, saturation) = WheelCoordinates(column + 0.5 - Radius, Radius - row - 0.5);
            if (saturation <= 1)
                pixels[row * WheelSize + column] = unchecked((int)0xFF000000) | ToRgb(hue, saturation, 1);
        }
        var result = BitmapSource.Create(WheelSize, WheelSize, 96, 96, PixelFormats.Bgra32, null, pixels, WheelSize * 4);
        result.Freeze();
        return result;
    }

    private static int ToRgb(double hue, double saturation, double brightness)
    {
        var position = hue * 6;
        var sector = (int)position;
        var fraction = position - sector;
        var low = brightness * (1 - saturation);
        var rising = brightness * (1 - saturation * (1 - fraction));
        var falling = brightness * (1 - saturation * fraction);
        var (red, green, blue) = (sector % 6) switch
        {
            0 => (brightness, rising, low),
            1 => (falling, brightness, low),
            2 => (low, brightness, rising),
            3 => (low, falling, brightness),
            4 => (rising, low, brightness),
            _ => (brightness, low, falling)
        };
        return Channel(red) << 16 | Channel(green) << 8 | Channel(blue);

        static int Channel(double value) => (int)Math.Round(value * 255, MidpointRounding.AwayFromZero);
    }
}
