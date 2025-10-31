// <copyright file="StateSet.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.States
{
    using BovineLabs.Grove;
    using BovineLabs.Grove.Core;
    using Unity.Entities;

    public struct StateIfData
    {
        internal int Value;
        internal short CurrentStateKey;
        internal bool Inverted;
        internal BlobPtr<ExecutionHeader> True;
        internal BlobPtr<ExecutionHeader> False;
    }

    public static class StateIf
    {
        [ExecuteNode((int)ExecutionType.StateIf)]
        public static void Execute<T>(ref StateIfData data, in EntityContext entityContext, ref T context)
            where T : unmanaged, IContext<T>
        {
            var graphState = context.GetState(entityContext.EntityIndexInChunk);
            var state = graphState.GetOrAddRef(data.CurrentStateKey, 0);
            if (state == data.Value ^ data.Inverted)
            {
                data.True.Value.Execute(entityContext, ref context);
            }
            else
            {
                data.False.Value.Execute(entityContext, ref context);
            }
        }
    }
}
