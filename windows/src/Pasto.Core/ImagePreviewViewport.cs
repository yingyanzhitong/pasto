namespace Pasto.Core;

public readonly record struct ImagePreviewFrame(double X, double Y, double Width, double Height);

public sealed class ImagePreviewViewport
{
    private double _width;
    private double _height;
    private double _imageWidth;
    private double _imageHeight;
    private double _panX;
    private double _panY;
    private double _minimumScale = 1;

    public double Scale { get; private set; } = 1;
    public int QuarterTurns { get; private set; }
    public ImagePreviewFrame Frame { get; private set; }
    public bool CanPanX => Frame.Width > _width;
    public bool CanPanY => Frame.Height > _height;

    private double OrientedWidth => (QuarterTurns & 1) == 0 ? _imageWidth : _imageHeight;
    private double OrientedHeight => (QuarterTurns & 1) == 0 ? _imageHeight : _imageWidth;

    public void SetImage(double width, double height)
    {
        if ((_imageWidth, _imageHeight) == (width, height)) return;
        (_imageWidth, _imageHeight) = (width, height);
        _panX = _panY = 0;
        Refit(useMinimum: true);
    }

    public void Resize(double width, double height)
    {
        if ((_width, _height) == (width, height)) return;
        (_width, _height) = (width, height);
        _panX = _panY = 0;
        Refit(useMinimum: true);
    }

    public void Rotate(int quarterTurns)
    {
        if (QuarterTurns == quarterTurns) return;
        var wasAtFit = Scale == _minimumScale;
        QuarterTurns = quarterTurns;
        Refit(useMinimum: wasAtFit);
    }

    private void Refit(bool useMinimum)
    {
        if (_width <= 0 || _height <= 0 || _imageWidth <= 0 || _imageHeight <= 0)
        {
            Frame = default;
            return;
        }
        var fit = Math.Min(1, Math.Min(_width / _imageWidth, _height / _imageHeight));
        _minimumScale = Math.Min(_imageWidth * fit / OrientedWidth, _imageHeight * fit / OrientedHeight);
        Scale = useMinimum ? _minimumScale : Math.Max(Scale, _minimumScale);
        Arrange();
    }

    public bool Zoom(double factor, double anchorX, double anchorY)
    {
        if (Frame.Width <= 0 || factor <= 0 || !double.IsFinite(factor)) return false;
        var newScale = Math.Clamp(Scale * factor, _minimumScale, 2);
        if (newScale == Scale) return false;
        var ratio = newScale / Scale;
        _panX = anchorX - _width / 2 - (anchorX - _width / 2 - _panX) * ratio;
        _panY = anchorY - _height / 2 - (anchorY - _height / 2 - _panY) * ratio;
        Scale = newScale;
        Arrange();
        return true;
    }

    public bool Pan(double deltaX, double deltaY)
    {
        if (Frame.Width <= 0) return false;
        var before = Frame;
        _panX += deltaX;
        _panY += deltaY;
        Arrange();
        return before != Frame;
    }

    private void Arrange()
    {
        var width = OrientedWidth * Scale;
        var height = OrientedHeight * Scale;
        _panX = ClampPan(_panX, width, _width);
        _panY = ClampPan(_panY, height, _height);
        Frame = new((_width - width) / 2 + _panX, (_height - height) / 2 + _panY, width, height);
    }

    private static double ClampPan(double pan, double content, double viewport)
    {
        var limit = Math.Max(0, (content - viewport) / 2);
        return Math.Clamp(pan, -limit, limit);
    }
}
