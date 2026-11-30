using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using global::Windows.Graphics.Effects;
using WinRT;

namespace Pasto.Windows;

[Guid("2FC57384-A068-44D7-A331-30982FCF7177")]
[WindowsRuntimeType]
[WindowsRuntimeHelperType(typeof(CompositionEffectDescriptionAbi))]
internal interface IGraphicsEffectInterop;

internal sealed class CompositionEffectDescription(Guid id, string name, IGraphicsEffectSource source,
    (string Name, object Value)[] properties) : IGraphicsEffect, IGraphicsEffectSource, IGraphicsEffectInterop
{
    public string Name { get; set; } = name;
    internal Guid Id { get; } = id;
    internal IGraphicsEffectSource Source { get; } = source;
    internal (string Name, object Value)[] Properties { get; } = properties;
}

[Guid("2FC57384-A068-44D7-A331-30982FCF7177")]
internal static unsafe class CompositionEffectDescriptionAbi
{
    private const int InvalidArgument = unchecked((int)0x80070057);
    private static readonly Guid PropertyValueId = new("4BD682DD-7554-40E9-9A9B-82654EDE7E62");
    public static readonly IntPtr AbiToProjectionVftablePtr = CreateVtable();

    private static IntPtr CreateVtable()
    {
        // IUnknown followed by the six slots in windows.graphics.effects.interop.h.
        var result = ComWrappersSupport.AllocateVtableMemory(typeof(CompositionEffectDescriptionAbi), IntPtr.Size * 9);
        var vtable = (IntPtr*)result;
        new ReadOnlySpan<IntPtr>((void*)ComWrappersSupport.IUnknownVftblPtr, 3).CopyTo(new Span<IntPtr>(vtable, 3));
        vtable[3] = (IntPtr)(delegate* unmanaged[Stdcall]<IntPtr, Guid*, int>)&GetEffectId;
        vtable[4] = (IntPtr)(delegate* unmanaged[Stdcall]<IntPtr, char*, uint*, uint*, int>)&GetNamedPropertyMapping;
        vtable[5] = (IntPtr)(delegate* unmanaged[Stdcall]<IntPtr, uint*, int>)&GetPropertyCount;
        vtable[6] = (IntPtr)(delegate* unmanaged[Stdcall]<IntPtr, uint, IntPtr*, int>)&GetProperty;
        vtable[7] = (IntPtr)(delegate* unmanaged[Stdcall]<IntPtr, uint, IntPtr*, int>)&GetSource;
        vtable[8] = (IntPtr)(delegate* unmanaged[Stdcall]<IntPtr, uint*, int>)&GetSourceCount;
        return result;
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetEffectId(IntPtr self, Guid* id)
    {
        *id = ComWrappersSupport.FindObject<CompositionEffectDescription>(self).Id;
        return 0;
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetNamedPropertyMapping(IntPtr self, char* name, uint* index, uint* mapping)
    {
        *index = 0;
        *mapping = 0;
        if (name is null) return InvalidArgument;
        var propertyName = MemoryMarshal.CreateReadOnlySpanFromNullTerminated(name);
        var properties = ComWrappersSupport.FindObject<CompositionEffectDescription>(self).Properties;
        for (var i = 0; i < properties.Length; i++)
        {
            if (!propertyName.Equals(properties[i].Name.AsSpan(), StringComparison.Ordinal)) continue;
            *index = (uint)i;
            *mapping = 1; // GRAPHICS_EFFECT_PROPERTY_MAPPING_DIRECT
            return 0;
        }
        return InvalidArgument;
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetPropertyCount(IntPtr self, uint* count)
    {
        *count = (uint)ComWrappersSupport.FindObject<CompositionEffectDescription>(self).Properties.Length;
        return 0;
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetProperty(IntPtr self, uint index, IntPtr* value)
    {
        *value = IntPtr.Zero;
        var properties = ComWrappersSupport.FindObject<CompositionEffectDescription>(self).Properties;
        if (index >= properties.Length) return InvalidArgument;
        try
        {
            var inspectable = MarshalInspectable<object>.FromManaged(properties[index].Value);
            try
            {
                var iid = PropertyValueId;
                return Marshal.QueryInterface(inspectable, in iid, out *value);
            }
            finally { MarshalInspectable<object>.DisposeAbi(inspectable); }
        }
        catch (Exception error) { return error.HResult; }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetSource(IntPtr self, uint index, IntPtr* source)
    {
        *source = IntPtr.Zero;
        if (index != 0) return InvalidArgument;
        try
        {
            var effect = ComWrappersSupport.FindObject<CompositionEffectDescription>(self);
            *source = MarshalInterface<IGraphicsEffectSource>.FromManaged(effect.Source);
            return 0;
        }
        catch (Exception error) { return error.HResult; }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetSourceCount(IntPtr self, uint* count)
    {
        *count = 1;
        return 0;
    }
}
