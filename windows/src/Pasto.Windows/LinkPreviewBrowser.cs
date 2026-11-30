using System.Runtime.InteropServices;
using System.Text;

namespace Pasto.Windows;

internal static class LinkPreviewBrowser
{
    internal const string DefaultCaption = "在浏览器中打开";

    internal static string CaptionFor(Uri target)
    {
        const uint protocolAssociation = 0x1000;
        const uint friendlyApplicationName = 4;
        var name = new StringBuilder(256);
        var capacity = (uint)name.Capacity;
        return AssocQueryString(protocolAssociation, friendlyApplicationName, target.Scheme, null, name, ref capacity) == 0 &&
            name.Length != 0
            ? $"在 {name} 中打开" : DefaultCaption;
    }

    [DllImport("shlwapi.dll", CharSet = CharSet.Unicode, EntryPoint = "AssocQueryStringW", ExactSpelling = true)]
    private static extern int AssocQueryString(uint flags, uint type, string association, string? extra,
        StringBuilder output, ref uint capacity);
}
