using System.Runtime.InteropServices;

namespace Pasto.Windows;

internal static class FilePreviewExplorer
{
    internal static bool Reveal(IReadOnlyList<string> paths)
    {
        var localPaths = paths.Select(path => FileCardPreview.TryReadLocalPath(path)?.Path)
            .OfType<string>().Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        if (localPaths.Length == 0 || CoInitializeEx(IntPtr.Zero, 0) < 0) return false;
        try
        {
            var opened = false;
            foreach (var group in localPaths.GroupBy(Path.GetDirectoryName, StringComparer.OrdinalIgnoreCase))
                opened |= SelectGroup(group.Key, group.ToArray());
            return opened;
        }
        finally { CoUninitialize(); }
    }

    private static bool SelectGroup(string? directory, string[] paths)
    {
        var itemIds = paths.Select(Parse).OfType<SafeItemId>().ToArray();
        if (itemIds.Length == 0) return false;
        try
        {
            if (itemIds.Length == 1)
                return SHOpenFolderAndSelectItems(itemIds[0].Pointer, 0, null, 0) == 0;

            using var parent = directory is null ? null : Parse(directory);
            if (parent is null) return false;
            var children = itemIds.Select(item => ILFindLastID(item.Pointer)).ToArray();
            return SHOpenFolderAndSelectItems(parent.Pointer, (uint)children.Length, children, 0) == 0;
        }
        finally
        {
            foreach (var id in itemIds) id.Dispose();
        }
    }

    private static SafeItemId? Parse(string path) =>
        SHParseDisplayName(path, IntPtr.Zero, out var id, 0, IntPtr.Zero) == 0 && id != IntPtr.Zero
            ? new SafeItemId(id) : null;

    private sealed class SafeItemId(IntPtr pointer) : IDisposable
    {
        internal IntPtr Pointer { get; } = pointer;
        public void Dispose() => Marshal.FreeCoTaskMem(Pointer);
    }

    [DllImport("ole32.dll")]
    private static extern int CoInitializeEx(IntPtr reserved, uint initialization);
    [DllImport("ole32.dll")]
    private static extern void CoUninitialize();
    [DllImport("shell32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int SHParseDisplayName(string name, IntPtr context, out IntPtr item, uint flags, IntPtr attributes);
    [DllImport("shell32.dll")]
    private static extern IntPtr ILFindLastID(IntPtr item);
    [DllImport("shell32.dll")]
    private static extern int SHOpenFolderAndSelectItems(IntPtr folder, uint count, [In] IntPtr[]? items, uint flags);
}
