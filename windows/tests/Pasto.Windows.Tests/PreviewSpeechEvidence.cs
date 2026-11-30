using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Pasto.Core;
using Pasto.Windows;

internal static partial class Program
{
    private static async Task VerifyPreviewSpeechAsync()
    {
        const string fixture = "Alpha beta gamma\n下一行 今日阅读。";
        var directory = Directory.CreateTempSubdirectory("pasto-preview-speech-");
        try
        {
            await using var repository = new ClipboardRepository(directory.FullName);
            var id = await repository.SaveAsync(new(ClipboardKind.Text, fixture, "测试应用",
                new Dictionary<string, byte[]> { [DataFormats.UnicodeText] = Encoding.UTF8.GetBytes(fixture) }));
            var voice = new PreviewSpeechProbe();
            var openedEngines = 0;
            var panel = new PanelWindow(repository, createSpeechVoice: () =>
            {
                Interlocked.Increment(ref openedEngines);
                return voice;
            });
            try
            {
                var clipboard = NativeMethods.GetClipboardSequenceNumber();
                var interfaceThread = Environment.CurrentManagedThreadId;
                panel.OpenOnMonitor(NativeMethods.GetForegroundWindow());
                var cards = (ListBox)panel.FindName("_cards");
                var popup = (Popup)panel.FindName("CardPreview");
                var body = (ContentControl)panel.FindName("CardPreviewBody");
                await WaitUntilAsync(() => cards.IsKeyboardFocusWithin && cards.SelectedItem is CardSlot slot && slot.Entry.Id == id);
                SendChord(0x20);
                await WaitUntilAsync(() => popup.IsOpen && body.Content is TextBox { Text: fixture, IsArrangeValid: true });
                var text = (TextBox)body.Content;
                text.Select(0, "Alpha beta".Length);

                var speech = await OpenSpeechMenuAsync(text);
                Require(Volatile.Read(ref openedEngines) == 0 && speech.Start.IsEnabled && !speech.Stop.IsEnabled,
                    "仅打开语音菜单时尚未初始化语音引擎");
                SaveScreenshot(speech.Surface, "preview-speech-anchored-idle");
                var startedAt = Stopwatch.GetTimestamp();
                Click(speech.Start);
                await WaitUntilAsync(() => voice.Phrases.Count == 1 && panel.PreviewSpeech.IsSpeaking);
                Require(voice.Phrases.First() == "Alpha beta" && voice.StartThread != interfaceThread, "朗读命令在后台使用当前选区");
                var submissionTime = Stopwatch.GetElapsedTime(startedAt, voice.LastSubmissionTimestamp);
                Console.WriteLine(FormattableString.Invariant($"Preview speech click to test voice submission: {submissionTime.TotalMilliseconds:F2} ms."));

                speech = await OpenSpeechMenuAsync(text);
                Require(speech.Stop.IsEnabled, "开始朗读后重新打开菜单可停止");
                SaveScreenshot(speech.Surface, "preview-speech-anchored-playing");
                text.ContextMenu.IsOpen = false;
                var header = (FrameworkElement)panel.FindName("CardPreviewHeader");
                var press = header.PointToScreen(new Point(header.ActualWidth / 2, header.ActualHeight / 2));
                await DragScreenToAsync(header, new Point(press.X + 90, press.Y - 16), null);
                await WaitUntilAsync(() => !popup.IsOpen && Application.Current.Windows.OfType<CardPreviewWindow>().Any(window => window.IsVisible));
                var detached = Application.Current.Windows.OfType<CardPreviewWindow>().Single(window => window.IsVisible);
                Require(ReferenceEquals(((ContentControl)detached.FindName("PreviewBody")).Content, text), "移出窗口保留原正文菜单");
                panel.ApplyPanelAppearance(true);
                speech = await OpenSpeechMenuAsync(text);
                Require(speech.Stop.IsEnabled && Volatile.Read(ref openedEngines) == 1, "独立预览接管同一次朗读");
                SaveScreenshot(speech.Surface, "preview-speech-detached-playing");
                Click(speech.Stop);
                await WaitUntilAsync(() => voice.StopCount == 1 && !panel.PreviewSpeech.IsSpeaking);

                text.Focus();
                text.Select(0, 0);
                speech = await OpenSpeechMenuAsync(text, keyboard: true);
                Require(speech.Start.IsEnabled && !speech.Stop.IsEnabled && text.SelectionLength == 0,
                    "没有选区时可朗读全文，停止入口在空闲时禁用");
                SaveScreenshot(speech.Surface, "preview-speech-detached-full");
                Click(speech.Start);
                await WaitUntilAsync(() => voice.Phrases.Count == 2);
                Require(voice.Phrases.Last() == fixture, "无选区时将全文交给语音引擎");
                voice.Finish();
                await WaitUntilAsync(() => !panel.PreviewSpeech.IsSpeaking);
                speech = await OpenSpeechMenuAsync(text, keyboard: true);
                Require(!speech.Stop.IsEnabled && clipboard == NativeMethods.GetClipboardSequenceNumber(), "语音自然结束，剪贴板序号保持");
                SaveScreenshot(speech.Surface, "preview-speech-detached-idle");
                detached.Close();
            }
            finally { panel.CloseForExit(); }
            await WaitUntilAsync(() => voice.Disposed);
        }
        finally { directory.Delete(recursive: true); }

        static void Click(MenuItem item) => ClickScreen(item.PointToScreen(new Point(item.ActualWidth / 2, item.ActualHeight / 2)));

        async Task<(MenuItem Start, MenuItem Stop, FrameworkElement Surface)> OpenSpeechMenuAsync(TextBox text, bool keyboard = false)
        {
            if (keyboard) SendChord(0x10, 0x79);
            else
            {
                var glyph = text.GetRectFromCharacterIndex(8);
                ClickScreen(text.PointToScreen(new Point(glyph.Left + 1, glyph.Top + glyph.Height / 2)), rightButton: true);
            }
            await WaitUntilAsync(() => text.ContextMenu is { IsOpen: true, ActualHeight: > 0 });
            var speech = text.ContextMenu.Items.OfType<MenuItem>().Single(item => Equals(item.Header, "语音"));
            Click(speech);
            var submenu = (Popup)speech.Template.FindName("PART_Popup", speech);
            await WaitUntilAsync(() => submenu.IsOpen && submenu.Child is FrameworkElement { ActualHeight: > 0 });
            return ((MenuItem)speech.Items[0], (MenuItem)speech.Items[1], (FrameworkElement)submenu.Child);
        }
    }

    private sealed class PreviewSpeechProbe : IPreviewSpeechVoice
    {
        private int _complete;
        private int _stops;
        private int _disposed;
        internal ConcurrentQueue<string> Phrases { get; } = new();
        internal int StartThread { get; private set; }
        internal long LastSubmissionTimestamp { get; private set; }
        internal int StopCount => Volatile.Read(ref _stops);
        internal bool Disposed => Volatile.Read(ref _disposed) != 0;
        public bool IsComplete => Volatile.Read(ref _complete) != 0;

        public void Start(string text)
        {
            Volatile.Write(ref _complete, 0);
            StartThread = Environment.CurrentManagedThreadId;
            LastSubmissionTimestamp = Stopwatch.GetTimestamp();
            Phrases.Enqueue(text);
        }

        public void Stop()
        {
            Finish();
            Interlocked.Increment(ref _stops);
        }

        public void Dispose() => Volatile.Write(ref _disposed, 1);

        internal void Finish() => Volatile.Write(ref _complete, 1);
    }
}
