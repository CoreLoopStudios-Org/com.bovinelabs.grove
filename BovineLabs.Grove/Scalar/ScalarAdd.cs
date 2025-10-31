// <copyright file="ScalarAdd.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Scalar
{
    using BovineLabs.Grove;
    using BovineLabs.Grove.Core;
    using Unity.Entities;

    public struct ScalarAddData
    {
        internal BlobPtr<DataHeader<float>> Value1;
        internal BlobPtr<DataHeader<float>> Value2;
    }

    /// <summary> A qualifier that always returns the same user defined score. </summary>
    public static class ScalarAdd
    {
        [DataNode((int)DataType.ScalarAdd)]
        public static float Calculate<T>(ref ScalarAddData data, in EntityContext entityContext, ref T context)
            where T : unmanaged, IContext<T>
        {
            return data.Value1.Value.Calculate(entityContext, ref context) + data.Value2.Value.Calculate(entityContext, ref context);
        }
    }
}
