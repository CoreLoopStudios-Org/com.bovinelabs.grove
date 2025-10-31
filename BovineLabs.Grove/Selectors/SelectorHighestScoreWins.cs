// <copyright file="SelectorHighestScoreWins.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Selectors
{
    using BovineLabs.Core.Assertions;
    using BovineLabs.Grove;
    using BovineLabs.Grove.Core;
    using Unity.Entities;

    public struct SelectorHighestScoreWinsData
    {
        internal BlobArray<BlobPtr<DataHeader<float>>> Qualifiers;
        internal BlobArray<BlobPtr<ExecutionHeader>> Actions;
    }

    /// <summary> Selects the highest scoring qualifier that returns a score the default qualifier. </summary>
    public static class SelectorHighestScoreWins
    {
        [ExecuteNode((int)ExecutionType.SelectorHighestScoreWins)]
        public static void Execute<T>(ref SelectorHighestScoreWinsData data, in EntityContext entityContext, ref T context)
            where T : unmanaged, IContext<T>
        {
            var count = data.Qualifiers.Length - 1;

            Check.Assume(count >= 0);
            Check.Assume(data.Qualifiers.Length == data.Actions.Length);

            var threshold = data.Qualifiers[count].Value.Calculate(in entityContext, ref context);
            var highRoller = count;

            for (var i = 0; i < count; i++)
            {
                ref var qualifier = ref data.Qualifiers[i];

                var score = qualifier.Value.Calculate(in entityContext, ref context);
                if (score > threshold)
                {
                    threshold = score;
                    highRoller = i;
                }
            }

            data.Actions[highRoller].Value.Execute(in entityContext, ref context);
        }
    }
}
