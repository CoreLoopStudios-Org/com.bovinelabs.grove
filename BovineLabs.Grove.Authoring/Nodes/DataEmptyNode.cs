// <copyright file="DataEmptyNode.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Authoring.Nodes
{
    using BovineLabs.Grove.Core;
    using Unity.Collections.LowLevel.Unsafe;
    using Unity.Entities;

    public abstract class DataEmptyNode<T> : DataNode<T>
        where T : unmanaged
    {
        protected sealed override INodeElement CreateElement()
        {
            return new DataEmptyNodeElement<T>(this);
        }
    }

    internal unsafe sealed class DataEmptyNodeElement<T> : DataNodeElement<T>
        where T : unmanaged
    {
        private readonly DataEmptyNode<T> node;

        public DataEmptyNodeElement(DataEmptyNode<T> node)
            : base(node)
        {
            this.node = node;
        }

        protected override void Create(ref BlobBuilder builder, ref BlobPtr<DataHeader<T>> ptr, GraphBuildState state)
        {
            if (state.TryGetNode(this.Data, out var intPtr))
            {
                builder.SetPointer(ref ptr, ref UnsafeUtility.AsRef<DataHeader<T>>(intPtr.ToPointer()));
                return;
            }

            ref var data = ref builder.Allocate(ref ptr);
            data.Type = this.node.GetNodeType();
            data.TypeHash = 0; // TODO

            state.AddNode(this.node, ref data);
        }
    }
}
