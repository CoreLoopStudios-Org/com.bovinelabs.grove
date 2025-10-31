// <copyright file="Header.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Core
{
    using Unity.Collections.LowLevel.Unsafe;

    public struct Header
    {
        /// <summary> The unique data type. </summary>
        public int Type;
        internal int TypeHash;
    }

    public static class HeaderExtensions
    {
        public static unsafe ref TD GetData<TD>(this ref Header header)
            where TD : unmanaged
        {
            return ref UnsafeUtility.AsRef<TD>((byte*)UnsafeUtility.AddressOf(ref header) + sizeof(Header));
        }
    }
}
