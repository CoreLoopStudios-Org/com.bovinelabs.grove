// <copyright file="ScalarConstant.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Scalar
{
    using BovineLabs.Grove;

    public struct ScalarConstantData<TD>
        where TD : unmanaged
    {
        internal TD ScoreValue;
    }

    public static class ScalarConstant
    {
        [DataNode((int)DataType.ScalarConstant)]
        public static T Calculate<T>(ref ScalarConstantData<T> data)
            where T : unmanaged
        {
            return data.ScoreValue;
        }
    }
}
