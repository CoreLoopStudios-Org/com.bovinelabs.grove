// <copyright file="CompareOperator.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Utility
{
    /// <summary> Range operators. </summary>
    public enum CompareOperator : byte
    {
        /// <summary> == </summary>
        Equals = 0,

        /// <summary> &lt;= </summary>
        LessThanEquals = 1,

        /// <summary> &lt; </summary>
        LessThan = 2,

        /// <summary> &&gt;= </summary>
        GreaterThanEquals = 3,

        /// <summary> &&gt; </summary>
        GreaterThan = 4,
    }
}
