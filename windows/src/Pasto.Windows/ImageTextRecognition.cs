using System.ComponentModel;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using Pasto.Core;

namespace Pasto.Windows;

internal static class ImageTextRecognition
{
    private static readonly SemaphoreSlim Gate = new(1, 1);
    private static readonly Dictionary<string, ImageTextLayout> Recent = new(StringComparer.Ordinal);
    private static readonly Queue<string> Order = new();

    internal static bool IsAvailable => File.Exists(Path.Combine(AppContext.BaseDirectory, "ocr", "tesseract.exe"));

    internal static Task<ImageTextLayout> ReadAsync(byte[] png, CancellationToken token) =>
        Task.Run<ImageTextLayout>(async () =>
        {
            if (!IsAvailable) return ImageTextLayout.Empty;
            var key = Convert.ToHexString(SHA256.HashData(png));
            await Gate.WaitAsync(token).ConfigureAwait(false);
            try
            {
                if (Recent.TryGetValue(key, out var cached)) return cached;
                using var stream = new MemoryStream(png, writable: false);
                var bitmap = FileCardPreview.ReadBitmap(stream, 2400, out _, 32_000_000);
                if (bitmap is null) return ImageTextLayout.Empty;
                token.ThrowIfCancellationRequested();
                var text = await RunAsync(ClipboardService.EncodePng(bitmap), token).ConfigureAwait(false);
                var layout = ImageTextLayout.ReadHocr(text, bitmap.PixelWidth, bitmap.PixelHeight);
                if (Recent.Count == 12) Recent.Remove(Order.Dequeue());
                Recent.Add(key, layout);
                Order.Enqueue(key);
                return layout;
            }
            finally { Gate.Release(); }
        }, token);

    private static async Task<string> RunAsync(byte[] png, CancellationToken token)
    {
        var root = Path.Combine(AppContext.BaseDirectory, "ocr");
        var start = new ProcessStartInfo(Path.Combine(root, "tesseract.exe"))
        {
            WorkingDirectory = root, RedirectStandardInput = true, RedirectStandardOutput = true,
            RedirectStandardError = true, StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8,
            StandardInputEncoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
            UseShellExecute = false, CreateNoWindow = true
        };
        foreach (var argument in new[] { "stdin", "stdout", "--tessdata-dir", "tessdata",
            "-l", "eng+chi_sim+chi_tra", "--psm", "11", "-c", "hocr_char_boxes=1", "hocr" }) start.ArgumentList.Add(argument);
        start.Environment["OMP_THREAD_LIMIT"] = "1";

        using var process = Process.Start(start) ?? throw new IOException("无法启动图片文字识别。");
        using var registration = token.Register(() =>
        {
            try { process.Kill(); }
            catch (InvalidOperationException) { }
            catch (Win32Exception) { }
        });
        var output = process.StandardOutput.ReadToEndAsync();
        var errors = process.StandardError.ReadToEndAsync();
        var input = process.StandardInput;
        await input.BaseStream.WriteAsync(png, token).ConfigureAwait(false);
        input.Close();
        await process.WaitForExitAsync(token).ConfigureAwait(false);
        var result = await output.ConfigureAwait(false);
        await errors.ConfigureAwait(false);
        if (process.ExitCode != 0) throw new IOException("图片文字识别未能完成。");
        return result;
    }
}
