// <copyright file="SelectorFirstScoreWins.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Selectors
{
    using BovineLabs.Core.Assertions;
    using BovineLabs.Grove;
    using BovineLabs.Grove.Core;
    using Unity.Entities;

    public struct SelectorFirstScoreWinsData
    {
        internal BlobArray<BlobPtr<DataHeader<float>>> Qualifiers;
        internal BlobArray<BlobPtr<ExecutionHeader>> Actions;
    }

    /// <summary> Selects the first qualifier that returns a score above the threshold of the default qualifier. </summary>
    public static class SelectorFirstScoreWins
    {
        [ExecuteNode((int)ExecutionType.SelectorFirstScoreWins)]
        public static void Execute<T>(ref SelectorFirstScoreWinsData data, in EntityContext entityContext, ref T context)
            where T : unmanaged, IContext<T>
        {
            var count = data.Qualifiers.Length - 1;

            Check.Assume(count >= 0);
            Check.Assume(data.Qualifiers.Length == data.Actions.Length);

            var threshold = data.Qualifiers[count].Value.Calculate(in entityContext, ref context);

            for (var i = 0; i < count; i++)
            {
                ref var qualifier = ref data.Qualifiers[i];
                var score = qualifier.Value.Calculate(in entityContext, ref context);

                if (score > threshold)
                {
                    data.Actions[i].Value.Execute(in entityContext, ref context);
                    return;
                }
            }

            data.Actions[count].Value.Execute(in entityContext, ref context);
        }
    }
}
