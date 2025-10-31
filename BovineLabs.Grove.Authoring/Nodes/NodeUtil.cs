// <copyright file="NodeUtil.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Authoring.Nodes
{
    using System.Collections.Generic;
    using System.Linq;
    using BovineLabs.Grove.Core;
    using BovineLabs.Grove.Executions;
    using Unity.Burst;
    using Unity.Collections.LowLevel.Unsafe;
    using Unity.Entities;
    using UnityEditor.Experimental.GraphView;
    using UnityEngine;

    public static class NodeUtil
    {
        /// <summary> Allocates and writes the header. </summary>
        /// <param name="builder"> The builder. </param>
        /// <param name="ptr"> The blob. </param>
        /// <param name="type"> The unique node type key. </param>
        /// <typeparam name="TNode"> The type of node base. </typeparam>
        /// <typeparam name="T"> The type of node. </typeparam>
        /// <returns> A reference to the node data. </returns>
        public static ref BlobData<TNode, T> Allocate<TNode, T>(ref BlobBuilder builder, ref BlobPtr<TNode> ptr, int type)
            where TNode : unmanaged, INode
            where T : unmanaged
        {
            ref var blob = ref AsFullBlob<TNode, T>(ref ptr);
            ref var execution = ref builder.Allocate(ref blob);
            execution.Header.Type = type;
            execution.Header.TypeHash = BurstRuntime.GetHashCode32<T>();
            return ref execution;
        }

        public static ref BlobPtr<BlobData<THeader, TValue>> AsFullBlob<THeader, TValue>(ref BlobPtr<THeader> blob)
            where THeader : unmanaged, INode
            where TValue : unmanaged
        {
            return ref UnsafeUtility.As<BlobPtr<THeader>, BlobPtr<BlobData<THeader, TValue>>>(ref blob);
        }

        public static void AllocateExecutions(
            ref BlobBuilder builder, ref BlobArray<BlobPtr<ExecutionHeader>> executions, GraphBuildState state, ExecutionNodeElement[][] nodePorts)
        {
            var actionBlob = builder.Allocate(ref executions, nodePorts.Length);
            for (var index = 0; index < nodePorts.Length; index++)
            {
                var nodes = nodePorts[index];

                AllocateExecution(ref builder, ref actionBlob[index], state, nodes);
            }
        }

        public static void AllocateDefaultExecution(ref BlobBuilder builder, ref BlobPtr<ExecutionHeader> blobPtr)
        {
            ref var execution = ref builder.Allocate(ref blobPtr);
            execution.Type = (int)ExecutionType.Default;
            execution.TypeHash = 0; // TODO
        }

        public static void AllocateExecution(
            ref BlobBuilder builder, ref BlobPtr<ExecutionHeader> execution, GraphBuildState state, ExecutionNodeElement[] nodes)
        {
            if (nodes == null || nodes.Length == 0)
            {
                AllocateDefaultExecution(ref builder, ref execution);
            }
            else if (nodes.Length == 1)
            {
                nodes[0].CreateNode(ref builder, ref execution, state);
            }
            else
            {
                AllocateExecutionComposite(ref builder, ref execution, state, nodes);
            }
        }

        public static void AllocateExecutionComposite(
            ref BlobBuilder builder, ref BlobPtr<ExecutionHeader> ptr, GraphBuildState state, ExecutionNodeElement[] nodes)
        {
            ref var execution = ref Allocate<ExecutionHeader, CompositeData>(ref builder, ref ptr, (int)ExecutionType.Composite);

            var blobNodes = builder.Allocate(ref execution.Value.Executions, nodes.Length);
            for (var i = 0; i < nodes.Length; i++)
            {
                nodes[i].CreateNode(ref builder, ref blobNodes[i], state);
            }
        }

        public static void AllocateExecution(ref BlobBuilder builder, ref BlobPtr<ExecutionHeader> execution, GraphBuildState state, GraphPort port)
        {
            AllocateExecution(ref builder, ref execution, state, GetOutputExecutionNodes(port).ToArray());
        }

        public static void AllocateDataNode<T>(ref BlobBuilder builder, ref BlobPtr<DataHeader<T>> data, GraphBuildState state, GraphPort port)
            where T : unmanaged
        {
            if (TryGetInputDataNode<T>(port, out var inputNode))
            {
                inputNode.CreateNode(ref builder, ref data, state);
            }
            else
            {
                DataNodeElement<T>.CreateDefault(ref builder, ref data);
            }
        }

        public static BlobBuilderArray<BlobPtr<DataHeader<T>>> AllocateDataNodes<T>(ref BlobBuilder builder, ref BlobArray<BlobPtr<DataHeader<T>>> array, GraphBuildState state, GraphPort port)
            where T : unmanaged
        {
            var nodes = GetInputDataNodes<T>(port).ToArray();
            var blobArray = builder.Allocate(ref array, nodes.Length);

            for (var i = 0; i < nodes.Length; i++)
            {
                nodes[i].CreateNode(ref builder, ref blobArray[i], state);
            }

            return blobArray;
        }

        public static IEnumerable<DataNodeElement<T>> GetInputDataNodes<T>(Port port)
            where T : unmanaged
        {
            return port
                .connections
                .Where(p => p.output.portType == p.input.portType)
                .Select(c => c.output.node as DataNodeElement<T>)
                .Where(c => c != null)
                .OrderBy(c => c.worldBound.y);
        }

        public static IEnumerable<ExecutionNodeElement> GetOutputExecutionNodes(Port port)
        {
            return port
                .connections
                .Where(p => p.output.portType == p.input.portType)
                .Select(c => c.input.node as ExecutionNodeElement)
                .Where(c => c != null)
                .OrderBy(c => c.worldBound.y);
        }

        public static void AddPortAndConnectionsElements(List<GraphElement> list, GraphPort port)
        {
            list.Add(port);

            if (!port.connected)
            {
                return;
            }

            foreach (var connection in port.connections)
            {
                list.Add(connection);
            }
        }

        public static bool TryGetInputDataNode<T>(Port port, out DataNodeElement<T> node)
            where T : unmanaged
        {
            var data = port
                .connections
                .Where(e => e.output.portType == e.input.portType)
                .Select(e => e.output.node as DataNodeElement<T>)
                .Where(n => n != null)
                .ToArray();

            switch (data.Length)
            {
                case 0:
                    node = null;
                    return false;
                case > 1:
                    Debug.LogError("Multiple data nodes connected");
                    node = data[0];
                    return true;
                default:
                    node = data[0];
                    return true;
            }
        }
    }
}
