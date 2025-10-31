// <copyright file="QualifierSumAllAboveThreshold.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Qualifiers
{
    using BovineLabs.Grove;
    using BovineLabs.Grove.Core;
    using Unity.Entities;

    public struct QualifierSumAllAboveThresholdData
    {
        internal BlobArray<BlobPtr<DataHeader<float>>> Scorers;
        internal BlobPtr<DataHeader<float>> Threshold;
    }

    /// <summary> Qualifier that sums all scores above the threshold. </summary>
    public static class QualifierSumAllAboveThreshold
    {
        [DataNode((int)DataType.QualifierSumAllAboveThreshold)]
        public static float Calculate<T>(ref QualifierSumAllAboveThresholdData data, in EntityContext entityContext, ref T context)
            where T : unmanaged, IContext<T>
        {
            var sum = 0f;
            var threshold = data.Threshold.Value.Calculate(in entityContext, ref context);

            for (var i = 0; i < data.Scorers.Length; i++)
            {
                var score = data.Scorers[i].Value.Calculate(in entityContext, ref context);
                if (score > threshold)
                {
                    sum += score;
                }
            }

            return sum;
        }
    }
}
