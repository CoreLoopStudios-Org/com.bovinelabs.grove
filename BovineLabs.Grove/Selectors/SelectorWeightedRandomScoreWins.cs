// <copyright file="SelectorWeightedRandomScoreWins.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Selectors
{
    using BovineLabs.Core.Assertions;
    using BovineLabs.Core.Utility;
    using BovineLabs.Grove;
    using BovineLabs.Grove.Core;
    using Unity.Entities;
    using Unity.Mathematics;

    public struct SelectorWeightedRandomScoreWinsData
    {
        internal BlobArray<BlobPtr<DataHeader<float>>> Qualifiers;
        internal BlobArray<BlobPtr<ExecutionHeader>> Actions;
    }

    /// <summary>
    /// Selects a qualifier based off a weighted random roll between all qualifiers above the threshold.
    /// If 1 qualifier returns a score of 3 and the second returns a score of 1,
    /// then the first qualifier has a 75% chance to be selected and the second has a 25% chance to be selected.
    /// Negative scores are treated as 0.
    /// The default qualifier is only selected if all qualifiers return 0 or there are no other qualifiers.
    /// </summary>
    public static unsafe class SelectorWeightedRandomScoreWins
    {
        [ExecuteNode((int)ExecutionType.SelectorWeightedRandomScoreWins)]
        public static void Execute<T>(ref SelectorWeightedRandomScoreWinsData data, in EntityContext entityContext, ref T context)
            where T : unmanaged, IContext<T>
        {
            var count = data.Qualifiers.Length - 1;

            Check.Assume(count >= 0);
            Check.Assume(data.Qualifiers.Length == data.Actions.Length);

            if (count == 0)
            {
                data.Actions[count].Value.Execute(in entityContext, ref context);
                return;
            }

            var threshold = data.Qualifiers[count].Value.Calculate(in entityContext, ref context);

            var scores = stackalloc float[count];
            var sum = 0f;

            // TODO we need to check this seems off

            for (var i = 0; i < count; i++)
            {
                ref var qualifier = ref data.Qualifiers[i];

                var score = qualifier.Value.Calculate(in entityContext, ref context);
                sum += score > threshold ? math.max(0, score) : 0;
                scores[i] = sum;
            }

            var result = GlobalRandom.NextFloat(0, sum);

            for (var i = 0; i < count; i++)
            {
                if (result < scores[i])
                {
                    data.Actions[i].Value.Execute(in entityContext, ref context);
                    return;
                }
            }

            data.Actions[count].Value.Execute(in entityContext, ref context);
        }
    }
}
