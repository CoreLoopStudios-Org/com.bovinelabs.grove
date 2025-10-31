// <copyright file="QualifierMinimumOrNothing.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Qualifiers
{
    using BovineLabs.Grove;
    using BovineLabs.Grove.Core;
    using Unity.Entities;

    public struct QualifierMinimumOrNothingData
    {
        internal BlobArray<BlobPtr<DataHeader<float>>> Scorers;
        internal BlobPtr<DataHeader<float>> Threshold;
    }

    /// <summary> Qualifier that sums all the scorers and returns the value if the sum is above the threshold otherwise returns 0. </summary>
    public static class QualifierMinimumOrNothing
    {
        [DataNode((int)DataType.QualifierMinimumOrNothing)]
        public static float Calculate<T>(ref QualifierMinimumOrNothingData data, in EntityContext entityContext, ref T context)
            where T : unmanaged, IContext<T>
        {
            var sum = 0f;
            var threshold = data.Threshold.Value.Calculate(in entityContext, ref context);

            for (var i = 0; i < data.Scorers.Length; i++)
            {
                sum += data.Scorers[i].Value.Calculate(in entityContext, ref context);
            }

            return sum <= threshold ? 0f : sum;
        }
    }
}
