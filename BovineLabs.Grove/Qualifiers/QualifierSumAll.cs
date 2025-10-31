// <copyright file="QualifierSumAll.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Qualifiers
{
    using BovineLabs.Grove;
    using BovineLabs.Grove.Core;
    using Unity.Entities;

    public struct QualifierSumAllData
    {
        internal BlobArray<BlobPtr<DataHeader<float>>> Scorers;
    }

    /// <summary> Qualifier that sums all scores. </summary>
    public static class QualifierSumAll
    {
        [DataNode((int)DataType.QualifierSumAll)]
        public static float Calculate<T>(ref QualifierSumAllData data, in EntityContext entityContext, ref T context)
            where T : unmanaged, IContext<T>
        {
            var sum = 0f;

            for (var i = 0; i < data.Scorers.Length; i++)
            {
                sum += data.Scorers[i].Value.Calculate(in entityContext, ref context);
            }

            return sum;
        }
    }
}
