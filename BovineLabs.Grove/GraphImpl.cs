// <copyright file="GraphImpl.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

#if UNITY_EDITOR && !BL_GRAPH_DISABLE_DEBUGGER
#define GRAPH_DEBUGGER
#endif

namespace BovineLabs.Grove
{
    using BovineLabs.Core;
    using BovineLabs.Grove.Core;
    using Unity.Collections;
    using Unity.Entities;

    public struct GraphImpl<T>
        where T : unmanaged, IContext<T>, IContextGenerator<T>
    {
        private T context;

#if BL_DEBUG || UNITY_EDITOR
        private EntityQuery selectionQuery;
#endif

        public GraphImpl(ref SystemState state)
        {
            this.context = default;
            this.context.CreateGenerated(ref state);
            this.context.Create(ref state);

#if BL_DEBUG || UNITY_EDITOR
            this.selectionQuery = new EntityQueryBuilder(Allocator.Temp).WithAll<SelectedEntity>().Build(ref state);
#endif
        }

        public GraphExecution<T> GetExecution(ref SystemState state)
        {
            this.context.UpdateGenerated(ref state);
            this.context.Update(ref state);

#if BL_DEBUG || UNITY_EDITOR
            this.selectionQuery.CompleteDependency();
            this.selectionQuery.TryGetSingleton(out SelectedEntity selectedEntity);
#endif

            return new GraphExecution<T>
            {
                Context = this.context,
                EntityContext = new EntityContext
                {
                    ElapsedTime = state.WorldUnmanaged.Time.ElapsedTime,
                    DeltaTime = state.WorldUnmanaged.Time.DeltaTime,
                },
#if BL_DEBUG || UNITY_EDITOR
                SelectedEntity = selectedEntity.Value,
#endif
            };
        }
    }
}
