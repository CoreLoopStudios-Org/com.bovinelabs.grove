// <copyright file="QualifierAllOrNothing.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Qualifiers
{
    using BovineLabs.Grove;
    using BovineLabs.Grove.Core;
    using Unity.Entities;

    public struct QualifierAllOrNothingData
    {
        internal BlobArray<BlobPtr<DataHeader<float>>> Scorers;
        internal BlobPtr<DataHeader<float>> Threshold;
    }

    /// <summary> Qualifier that requires all scores to be above the threshold otherwise returns 0. </summary>
    public static class QualifierAllOrNothing
    {
        [DataNode((int)DataType.QualifierAllOrNothing)]
        public static float Calculate<T>(ref QualifierAllOrNothingData data, in EntityContext entityContext, ref T context)
            where T : unmanaged, IContext<T>
        {
            var sum = 0f;
            var threshold = data.Threshold.Value.Calculate(in entityContext, ref context);

            for (var i = 0; i < data.Scorers.Length; i++)
            {
                var score = data.Scorers[i].Value.Calculate(in entityContext, ref context);
                if (score <= threshold)
                {
                    return 0f;
                }

                sum += score;
            }

            return sum;
        }
    }
}
