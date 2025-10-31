// <copyright file="OptionUtility.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Core
{
    using BovineLabs.Core.Assertions;
    using Unity.Collections.LowLevel.Unsafe;

    // Used by source generators
    public static class OptionUtility
    {
        public static ref TTo As<TFrom, TTo>(ref TFrom from)
            where TFrom : unmanaged
            where TTo : unmanaged
        {
            Check.Assume(UnsafeUtility.SizeOf<TFrom>() == UnsafeUtility.SizeOf<TTo>(), "Passed data that doesn't match the scorers expected type");
            return ref UnsafeUtility.As<TFrom, TTo>(ref from);
        }
    }
}
