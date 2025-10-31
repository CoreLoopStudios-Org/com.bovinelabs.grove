// <copyright file="Composite.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Executions
{
    using BovineLabs.Grove;
    using BovineLabs.Grove.Core;
    using Unity.Entities;

    public struct CompositeData
    {
        internal BlobArray<BlobPtr<ExecutionHeader>> Executions;
    }

    /// <summary> An action to execute multiple actions. </summary>
    public static class Composite
    {
        [ExecuteNode((int)ExecutionType.Composite)]
        public static void Execute<T>(ref CompositeData data, in EntityContext entityContext, ref T context)
            where T : unmanaged, IContext<T>
        {
            for (var i = 0; i < data.Executions.Length; i++)
            {
                data.Executions[i].Value.Execute(in entityContext, ref context);
            }
        }
    }
}
