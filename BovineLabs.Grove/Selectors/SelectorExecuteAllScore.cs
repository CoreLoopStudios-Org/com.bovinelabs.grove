// <copyright file="SelectorExecuteAllScore.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Selectors
{
    using BovineLabs.Core.Assertions;
    using BovineLabs.Grove;
    using BovineLabs.Grove.Core;
    using Unity.Entities;

    public struct SelectorExecuteAllScoreData
    {
        internal BlobArray<BlobPtr<DataHeader<float>>> Qualifiers;
        internal BlobArray<BlobPtr<ExecutionHeader>> Actions;
    }

    /// <summary>
    /// Executes all qualifiers that are above the threshold of the default qualifier.
    /// The default action will only execute if no other qualifier passed.
    /// </summary>
    public static class SelectorExecuteAllScore
    {
        [ExecuteNode((int)ExecutionType.SelectorExecuteAllScore)]
        public static void Execute<T>(ref SelectorExecuteAllScoreData data, in EntityContext entityContext, ref T context)
            where T : unmanaged, IContext<T>
        {
            var count = data.Qualifiers.Length - 1;

            Check.Assume(count >= 0);
            Check.Assume(data.Qualifiers.Length == data.Actions.Length);

            var threshold = data.Qualifiers[count].Value.Calculate(in entityContext, ref context);
            var executed = false;

            for (var i = 0; i < count; i++)
            {
                ref var qualifier = ref data.Qualifiers[i];
                var score = qualifier.Value.Calculate(in entityContext, ref context);

                if (score > threshold)
                {
                    data.Actions[i].Value.Execute(in entityContext, ref context);
                    executed = true;
                }
            }

            if (!executed)
            {
                data.Actions[count].Value.Execute(in entityContext, ref context);
            }
        }
    }
}
