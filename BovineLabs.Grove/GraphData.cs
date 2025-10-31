// <copyright file="GraphData.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove
{
    using BovineLabs.Core.Assertions;
    using BovineLabs.Core.Collections;
    using BovineLabs.Grove.Core;
    using Unity.Collections.LowLevel.Unsafe;
    using Unity.Entities;

    public struct GraphData
    {
        /// <summary> The root Input node. This will optionally not exist if the graph is not marked as requiring an input. </summary>
        public BlobPtr<ExecutionHeader> Root;

        /// <summary> All the nodes in the top level graph. </summary>
        public BlobHashMap<int, NodeUnion> RootNodes;

        /// <summary> All the nodes including in sub graphs. </summary>
        public BlobHashMap<int, NodeUnion> Nodes;

        public BlobArray<BlobPtr<DataHeader>> DebugData;
        public BlobArray<BlobPtr<ExecutionHeader>> DebugExecution;
    }

    public struct NodeUnion
    {
        public NodeType Type;
        public BlobPtr<Header> Node;
    }

    public enum NodeType : byte
    {
        Unknown = 0,
        Execution = 1,
        Data = 2,
    }

    public static class NodeUnionExtensions
    {
        public static ref DataHeader AsData(this ref NodeUnion union)
        {
            Check.Assume(union.Type == NodeType.Data, "Converting non-data node to data");
            return ref UnsafeUtility.As<Header, DataHeader>(ref union.Node.Value);
        }

        public static ref ExecutionHeader AsExecution(this ref NodeUnion union)
        {
            Check.Assume(union.Type == NodeType.Execution, "Converting non-execution node to execution");
            return ref UnsafeUtility.As<Header, ExecutionHeader>(ref union.Node.Value);
        }
    }
}
