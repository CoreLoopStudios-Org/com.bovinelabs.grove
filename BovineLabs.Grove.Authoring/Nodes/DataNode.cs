// <copyright file="DataNode.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Authoring.Nodes
{
    using System;
    using BovineLabs.Grove;
    using BovineLabs.Grove.Core;
    using Unity.Collections.LowLevel.Unsafe;
    using Unity.Entities;

    // Do not implement this, implement the generic variation
    public abstract class DataNode : NamedNode
    {
        public abstract Type ReturnType { get; }
    }

    public abstract class DataNode<T> : DataNode
    {
        public override Type ReturnType { get; } = typeof(T);
    }

    public abstract class DataNodeElement<T> : NamedNodeElement<DataHeader<T>>
        where T : unmanaged
    {
        private readonly DataNode<T> node;

        protected DataNodeElement(DataNode<T> data)
            : base(data)
        {
            this.node = data;
        }

        public static void CreateDefault(ref BlobBuilder builder, ref BlobPtr<DataHeader<T>> ptr)
        {
            ref var data = ref builder.Allocate(ref ptr);
            data.Type = (int)DataType.Default;
            data.TypeHash = 0;
        }

        public void CreateNode(ref BlobBuilder builder, ref BlobPtr<DataHeader<T>> ptr, GraphBuildState state)
        {
            var instanceChanges = state.ApplyInstanceValues(this.node);
            try
            {
                this.Create(ref builder, ref ptr, state);
            }
            finally
            {
                // Don't let user exceptions override actual data
                state.RevertInstanceValues(this.node, instanceChanges);
            }
        }

        protected override void OnDefineNode()
        {
            this.AddOutputDataPort<T>("Output", "Output");
        }
    }

    public abstract class DataNodeElement<TData, T> : DataNodeElement<T>
        where TData : unmanaged
        where T : unmanaged
    {
        private readonly DataNode<T> node;

        protected DataNodeElement(DataNode<T> data)
            : base(data)
        {
            this.node = data;
        }

        protected override unsafe void Create(ref BlobBuilder builder, ref BlobPtr<DataHeader<T>> ptr, GraphBuildState state)
        {
            if (state.TryGetNode(this.node, out var intPtr))
            {
                builder.SetPointer(ref ptr, ref UnsafeUtility.AsRef<DataHeader<T>>(intPtr.ToPointer()));
                return;
            }

            // TODO get type from TData
            ref var data = ref Allocate<TData>(ref builder, ref ptr, this.node.GetNodeType());
            state.AddNode(this.node, ref data.Header);
            state.AddDataNode<TData, T>(this.node, ref data.Header);
            this.Init(ref builder, ref data.Value, state);
        }

        protected abstract void Init(ref BlobBuilder builder, ref TData data, GraphBuildState state);
    }
}
