// <copyright file="StateSet.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.States
{
    using BovineLabs.Grove;
    using BovineLabs.Grove.Core;

    public struct StateSetData
    {
        internal int Value;
        internal short CurrentStateKey;
    }

    public static class StateSet
    {
        [ExecuteNode((int)ExecutionType.StateSet)]
        public static void Execute<T>(ref StateSetData data, in EntityContext entityContext, ref T context)
            where T : unmanaged, IContext<T>
        {
            var graphState = context.GetState(entityContext.EntityIndexInChunk);
            graphState.AddOrSet(data.CurrentStateKey, data.Value);
        }
    }
}
