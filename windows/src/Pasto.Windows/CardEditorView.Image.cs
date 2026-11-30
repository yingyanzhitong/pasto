using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Pasto.Core;

namespace Pasto.Windows;

internal sealed partial class CardEditorView
{
    private const int MaximumImagePixels = 32_000_000;
    private readonly Stack<int> _imageUndo = new();
    private readonly Stack<int> _imageRedo = new();
    private ClipboardImageEdit? _originalImage;
    private Size _originalImageSize;
    private int _imageQuarterTurns;
    private bool _imageMode;

    internal void ShowInitialImage(object? preview)
    {
        if (!_imageMode) return;
        if (preview is ImagePreviewCanvas { Source: { } source } canvas)
            EditImage.ShowImage(source, canvas.ImageSize);
        else if (preview is ThumbnailView { Source: BitmapSource thumb })
            EditImage.ShowImage(thumb, new Size(thumb.PixelWidth, thumb.PixelHeight));
    }

    private void InitializeImageEditor(Style buttonStyle)
    {
        _imageMode = true;
        Editor.Visibility = Visibility.Collapsed;
        EditImageCanvas.SetResourceReference(System.Windows.Controls.Border.BackgroundProperty, "PreviewCheckerboard");
        EditImageCanvas.Visibility = ImageRotationTools.Visibility = Visibility.Visible;
        RotateImageLeft.Style = RotateImageRight.Style = buttonStyle;
        RotateImageLeft.Click += (_, _) => RotateImage(-1);
        RotateImageRight.Click += (_, _) => RotateImage(1);
    }

    private async Task LoadImageAsync(CancellationToken token)
    {
        var original = await _repository.ReadImageEditAsync(_id, token);
        if (token.IsCancellationRequested) return;
        if (original is null)
        {
            EditStatus.Text = "此记录没有可编辑的图片。";
            return;
        }
        var preview = await Task.Run(() =>
        {
            using var stream = new MemoryStream(original.Png, writable: false);
            var bitmap = FileCardPreview.ReadBitmap(stream, 768, out var size, MaximumImagePixels);
            return (Bitmap: bitmap, Size: size);
        }, token);
        if (token.IsCancellationRequested) return;
        if (preview.Bitmap is null)
        {
            EditStatus.Text = "无法读取支持尺寸内的图片。";
            return;
        }
        _originalImage = original;
        _originalImageSize = preview.Size;
        EditImage.ShowImage(preview.Bitmap, preview.Size, preview.Bitmap.PixelWidth < preview.Size.Width ||
            preview.Bitmap.PixelHeight < preview.Size.Height ? read => ImagePreviewCanvas.ReadFullSizeAsync(original.Png, read) : null);
        ImageRotationTools.IsEnabled = true;
        DisplayImageRotation();
    }

    private void RotateImage(int direction)
    {
        if (_originalImage is null || _saving) return;
        _imageUndo.Push(_imageQuarterTurns);
        _imageRedo.Clear();
        _imageQuarterTurns = (_imageQuarterTurns + direction + 4) % 4;
        DisplayImageRotation();
    }

    private void RestoreImageRotation(Stack<int> from, Stack<int> to)
    {
        if (_saving || !from.TryPop(out var rotation)) return;
        to.Push(_imageQuarterTurns);
        _imageQuarterTurns = rotation;
        DisplayImageRotation();
    }

    private void DisplayImageRotation()
    {
        EditImage.Rotate(_imageQuarterTurns);
        var size = _originalImageSize;
        if ((_imageQuarterTurns & 1) != 0) size = new Size(size.Height, size.Width);
        EditStatus.Text = $"{size.Width:0} × {size.Height:0}";
        SaveEdit.IsEnabled = CanSave("");
    }

    private bool HandleImageKey(KeyEventArgs args)
    {
        var modifiers = Keyboard.Modifiers;
        if (modifiers == ModifierKeys.Control)
        {
            switch (args.Key)
            {
                case Key.L: RotateImage(-1); break;
                case Key.R: RotateImage(1); break;
                case Key.Z: RestoreImageRotation(_imageUndo, _imageRedo); break;
                case Key.Y: RestoreImageRotation(_imageRedo, _imageUndo); break;
                default: return false;
            }
        }
        else if (modifiers == (ModifierKeys.Control | ModifierKeys.Shift) && args.Key == Key.Z)
            RestoreImageRotation(_imageRedo, _imageUndo);
        else return false;
        return args.Handled = true;
    }

    private async Task<bool> SaveImageAsync(ClipboardImageEdit original)
    {
        var quarterTurns = _imageQuarterTurns;
        var token = _opening.Token;
        var edited = await Task.Run(() =>
        {
            using var stream = new MemoryStream(original.Png, writable: false);
            var source = FileCardPreview.ReadBitmap(stream, int.MaxValue, out _, MaximumImagePixels) ??
                throw new InvalidDataException("无法读取原始图片。");
            var rotated = new TransformedBitmap(source, new RotateTransform(quarterTurns * 90));
            var png = ClipboardService.EncodePng(rotated);
            token.ThrowIfCancellationRequested();
            return (rotated.PixelWidth, rotated.PixelHeight, Png: png, Thumbnail: ClipboardService.EncodeThumbnail(rotated));
        }, token);
        if (token.IsCancellationRequested) return false;
        return await _repository.UpdateImageEditAsync(original, edited.PixelWidth, edited.PixelHeight, edited.Png, edited.Thumbnail);
    }
}
