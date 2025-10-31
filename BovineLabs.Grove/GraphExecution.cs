// <copyright file="GraphExecution.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove
{
    using System;
    using BovineLabs.Grove.Core;
    using Unity.Burst.CompilerServices;
    using Unity.Entities;

    public struct GraphExecution<T>
        where T : unmanaged, IContext<T>, IContextGenerator<T>
    {
        public T Context;

        public EntityContext EntityContext;

#if BL_DEBUG || UNITY_EDITOR
        internal Entity SelectedEntity;
#endif

        public void SetChunk(in ArchetypeChunk chunk, int unfilteredChunkIndex)
        {
            this.Context.SetChunkGenerated(chunk, unfilteredChunkIndex);
            this.Context.SetChunk(chunk, unfilteredChunkIndex);
        }

        public void Execute(in Entity entity, int entityIndexInChunk, BlobAssetReference<GraphData> graph)
        {
            if (Hint.Unlikely(!graph.IsCreated))
            {
                return;
            }

            this.AssignEntityContext(entity, entityIndexInChunk);

            graph.Value.Root.Value.Execute(this.EntityContext, ref this.Context);

#if BL_DEBUG || UNITY_EDITOR
            if (!GraphConfigurable.DebugEnabled.Data || (GraphConfigurable.DebugSelected.Data && Hint.Likely(entity != this.SelectedEntity)))
            {
                return;
            }

            foreach (var n in graph.Value.Nodes)
            {
                switch (n.Value.Type)
                {
                    case NodeType.Execution:
                        n.Value.AsExecution().Debug(this.EntityContext, ref this.Context);
                        break;
                    case NodeType.Data:
                        n.Value.AsData().Debug(this.EntityContext, ref this.Context);
                        break;
                    case NodeType.Unknown:
                    default:
                        continue;
                }
            }
#endif
        }

        /// <summary>
        /// Assign the entity context for cases where we aren't executing on the input node.
        /// </summary>
        /// <param name="entity"> The entity. </param>
        /// <param name="entityIndexInChunk"> The entities index in chunk. </param>
        public void AssignEntityContext(in Entity entity, int entityIndexInChunk)
        {
            this.EntityContext.Entity = entity;
            this.EntityContext.EntityIndexInChunk = entityIndexInChunk;
        }
    }
}
