using System.Runtime.CompilerServices;

namespace BoF3;


[InlineArray(4)] public struct Array4<T> where T : unmanaged { public T Value; }
[InlineArray(8)] public struct Array8<T> where T : unmanaged { public T Value; }
[InlineArray(9)] public struct Array9<T> where T : unmanaged { public T Value; }
[InlineArray(10)] public struct Array10<T> where T : unmanaged { public T Value; }
[InlineArray(12)] public struct Array12<T> where T : unmanaged { public T Value; }
[InlineArray(16)] public struct Array16<T> where T : unmanaged { public T Value; }
[InlineArray(20)] public struct Array20<T> where T : unmanaged { public T Value; }
[InlineArray(32)] public struct Array32<T> where T : unmanaged { public T Value; }
[InlineArray(128)] public struct Array128<T> where T : unmanaged { public T Value; }
[InlineArray(256)] public struct Array256<T> where T : unmanaged { public T Value; }