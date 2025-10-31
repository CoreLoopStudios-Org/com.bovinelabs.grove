// <copyright file="ScalarMultiply.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Scalar
{
    using BovineLabs.Grove;
    using BovineLabs.Grove.Core;
    using Unity.Entities;

    public struct ScalarMultiplyData
    {
        internal BlobPtr<DataHeader<float>> Value1;
        internal BlobPtr<DataHeader<float>> Value2;
    }

    public static class ScalarMultiply
    {
        [DataNode((int)DataType.ScalarMultiply)]
        public static float Calculate<T>(ref ScalarMultiplyData data, in EntityContext entityContext, ref T context)
            where T : unmanaged, IContext<T>
        {
            return data.Value1.Value.Calculate(entityContext, ref context) * data.Value2.Value.Calculate(entityContext, ref context);
        }
    }
}
