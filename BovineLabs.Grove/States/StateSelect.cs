// <copyright file="StateSelect.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.States
{
    using BovineLabs.Core.Collections;
    using BovineLabs.Grove;
    using BovineLabs.Grove.Core;
    using Unity.Entities;

    public struct StateSelectData
    {
        internal BlobHashMap<int, BlobPtr<ExecutionHeader>> Executions;
        internal BlobHashMap<int, BlobPtr<ExecutionHeader>> OnEnter;
        internal BlobHashMap<int, BlobPtr<ExecutionHeader>> OnExit;
        internal short CurrentStateKey;
        internal short PreviousStateKey;
    }

    public static class StateSelect
    {
        [ExecuteNode((int)ExecutionType.StateSelect)]
        public static void Execute<T>(ref StateSelectData data, in EntityContext entityContext, ref T context)
            where T : unmanaged, IContext<T>
        {
            var graphState = context.GetState(entityContext.EntityIndexInChunk);

            int previousState;
            bool hasPrevious;

            if (graphState.TryGetValue(data.CurrentStateKey, out int state))
            {
                hasPrevious = graphState.TryGetValue(data.PreviousStateKey, out previousState);
            }
            else
            {
                graphState.AddOrSet(data.CurrentStateKey, 0);
                state = 0;
                previousState = -1;
                hasPrevious = false;
            }

            if (!hasPrevious || previousState != state)
            {
                graphState.AddOrSet(data.PreviousStateKey, state);

                // OnExiting a state. The first will have no previous
                // And there is no requirement for a state to have a previous state
                if (hasPrevious && data.OnExit.TryGetValue(previousState, out var onExit))
                {
                    onExit.Ref.Value.Execute(entityContext, ref context);
                }

                // OnEntering a new state, however there is no requirement for a state to have an OnEnter
                if (data.OnEnter.TryGetValue(state, out var onEnter) && onEnter.Ref.IsValid)
                {
                    onEnter.Ref.Value.Execute(entityContext, ref context);
                }
            }

            if (data.Executions.TryGetValue(state, out var execution))
            {
                execution.Ref.Value.Execute(entityContext, ref context);
            }
        }
    }
}
