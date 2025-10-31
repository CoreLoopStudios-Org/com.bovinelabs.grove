// <copyright file="ExecutionEmptyNode.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Authoring.Nodes
{
    using BovineLabs.Grove.Core;
    using Unity.Collections.LowLevel.Unsafe;
    using Unity.Entities;

    public abstract class ExecutionEmptyNode : ExecutionNode
    {
        protected sealed override INodeElement CreateElement()
        {
            return new ExecutionEmptyNodeElement(this);
        }
    }

    internal unsafe sealed class ExecutionEmptyNodeElement : ExecutionNodeElement
    {
        private readonly ExecutionEmptyNode node;

        public ExecutionEmptyNodeElement(ExecutionEmptyNode node)
            : base(node)
        {
            this.node = node;
        }

        protected override void Create(ref BlobBuilder builder, ref BlobPtr<ExecutionHeader> ptr, GraphBuildState state)
        {
            if (state.TryGetNode(this.Data, out var intPtr))
            {
                builder.SetPointer(ref ptr, ref UnsafeUtility.AsRef<ExecutionHeader>(intPtr.ToPointer()));
                return;
            }

            ref var execution = ref builder.Allocate(ref ptr);
            execution.Type = this.node.GetNodeType();
            execution.TypeHash = 0; // TODO

            state.AddNode(this.node, ref execution);
        }
    }
}
