// Minimal set of well-known types for Roslyn and NativeAOT. No managed heap.
namespace System
{
    public static unsafe class SpanHelpers
    {
        public static void ClearWithoutReferences(byte* p, nuint n)
        {
            while(n!=0){ *p++=0; n--; }
        }
    }
    public class Object { public nint methodTable; }
    public class ValueType {}
    public class Enum : ValueType {}
    public class Array {}
    public class Delegate {}
    public class MulticastDelegate : Delegate {}
    public class Attribute {}
    public class Exception {}
    public class Type {}
    public struct Void {}
    public struct Boolean {}
    public struct Char {}
    public struct Byte {}
    public struct SByte {}
    public struct Int16 {}
    public struct UInt16 {}
    public struct Int32 {}
    public struct UInt32 {}
    public struct Int64 {}
    public struct UInt64 {}
    public struct IntPtr {}
    public struct UIntPtr {}
    public struct Single {}
    public struct Double {}
    public struct RuntimeTypeHandle {}
    public struct RuntimeMethodHandle {}
    public struct RuntimeFieldHandle {}
    public sealed class String { public int length; public char first; }
    public enum AttributeTargets { All = 32767 }
    public sealed class AttributeUsageAttribute : Attribute
    {
        public AttributeUsageAttribute(AttributeTargets targets) {}
        public bool AllowMultiple { get; set; }
        public bool Inherited { get; set; }
    }
}
namespace System.Runtime
{
    public class RuntimeExportAttribute : System.Attribute
    {
        public RuntimeExportAttribute(string name) {}
    }
}
namespace System.Runtime.CompilerServices
{
    public enum MethodImplOptions {NoInlining=8}
    public sealed class MethodImplAttribute : System.Attribute { public MethodImplAttribute(MethodImplOptions options){} }
    public static class RuntimeFeature { public const string UnmanagedSignatureCallingConvention="UnmanagedSignatureCallingConvention"; }
    public class RuntimeHelpers {}
    public class IsVolatile {}
    public class CallConvCdecl {}
    public class CallConvStdcall {}
    public class FixedBufferAttribute : System.Attribute
    {
        public FixedBufferAttribute(System.Type t, int count){}
    }
    public class UnsafeValueTypeAttribute : System.Attribute {}
    public class CompilerGeneratedAttribute : System.Attribute {}
}
namespace System.Runtime.InteropServices
{
    public sealed class SuppressGCTransitionAttribute : System.Attribute {}
    public sealed class DllImportAttribute : System.Attribute
    {
        public DllImportAttribute(string dll) {}
        public bool ExactSpelling;
        public string EntryPoint;
    }
    public sealed class UnmanagedCallersOnlyAttribute : System.Attribute
    {
        public string EntryPoint;
    }
}