// <copyright file="GraphLink.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Executions
{
    using BovineLabs.Grove;
    using BovineLabs.Grove.Core;
    using Unity.Entities;

    public struct GraphLinkData
    {
        internal BlobPtr<ExecutionHeader> Executions;
    }

    /// <summary> An action to link to another graph. </summary>
    public static class GraphLink
    {
        [ExecuteNode((int)ExecutionType.GraphLink)]
        public static void Execute<T>(ref GraphLinkData data, in EntityContext entityContext, ref T context)
            where T : unmanaged, IContext<T>
        {
            data.Executions.Value.Execute(in entityContext, ref context);
        }
    }
}
