// <copyright file="GraphAsset.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Authoring
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using BovineLabs.Core.Collections;
    using BovineLabs.Core.Utility;
    using BovineLabs.Grove;
    using BovineLabs.Grove.Authoring.Nodes;
    using BovineLabs.Grove.Authoring.Nodes.Graph;
    using BovineLabs.Grove.Authoring.Views;
    using BovineLabs.Grove.Core;
    using Unity.Collections;
    using Unity.Collections.LowLevel.Unsafe;
    using Unity.Entities;
    using UnityEditor.Experimental.GraphView;
    using UnityEngine;

    public abstract class GraphAsset : ScriptableObject
    {
        [HideInInspector]
        public GraphSerializedData Graph = new();

        public virtual bool RequireInput => true;

        public BlobAssetReference<GraphData> Create(Dictionary<GraphVariantNode, int> variants, Dictionary<BaseNode, List<SerializedValue>> instanceValues, Dictionary<GraphAsset, GraphViewBase<GraphAsset>> cache)
        {
            var graphState = GraphBuildState.New(variants, instanceValues, cache);

            var model = this.GetInput<GraphInputNodeElement>(graphState);

            var blobBuilder = new BlobBuilder(Allocator.Temp);
            ref var graph = ref blobBuilder.ConstructRoot<GraphData>();

            if (model != null)
            {
                if (!model.TryCreate(ref blobBuilder, ref graph.Root, graphState))
                {
                    return default;
                }
            }
            else
            {
                if (this.RequireInput)
                {
                    Debug.LogError($"No {typeof(GraphInputNodeElement)} was found");
                    return default;
                }
            }

            this.CreateRootNodes(ref blobBuilder, ref graph, graphState);
            AssignNodes(ref blobBuilder, ref graph, graphState);
            AssignDebug(ref blobBuilder, ref graph, graphState);

            return blobBuilder.CreateBlobAssetReference<GraphData>(Allocator.Persistent);
        }

        internal bool Create<TInputNode>(ref BlobPtr<ExecutionHeader> execution, ref BlobBuilder blobBuilder, GraphBuildState state)
            where TInputNode : InputNodeElementBase
        {
            var model = this.GetInput<TInputNode>(state);
            if (model == null)
            {
                return false;
            }

            return model.TryCreate(ref blobBuilder, ref execution, state);
        }

        private void CreateRootNodes(ref BlobBuilder blobBuilder, ref GraphData graph, GraphBuildState graphState)
        {
            // No input but we don't require it, just build all nodes
            var allNodes = this.GetAllNodes(graphState);

            // Populate the all node mpa
            var nodeMap = blobBuilder.AllocateHashMap(ref graph.RootNodes, allNodes.Length);
            foreach (var n in allNodes)
            {
                NodeType type;

                if (n is ExecutionNodeElement)
                {
                    type = NodeType.Execution;
                }
                else if (TypeUtility.MatchesOpenGeneric(n.GetType(), typeof(DataNodeElement<>)))
                {
                    type = NodeType.Data;
                }
                else
                {
                    type = NodeType.Unknown;
                }

                ref var u = ref nodeMap.AddUnique(n.Data.GetInstanceID());
                u.Type = type;
                n.Create(ref blobBuilder, ref u.Node, graphState); // This will return on any existing node created from input
            }
        }

        private static unsafe void AssignNodes(ref BlobBuilder blobBuilder, ref GraphData graph, GraphBuildState graphState)
        {
            // Populate the all node mpa
            var allNodes = graphState.CreatedNodes;
            var nodeMap = blobBuilder.AllocateHashMap(ref graph.Nodes, allNodes.Count);
            foreach (var n in allNodes)
            {
                NodeType type = n.Key switch
                {
                    DataNode => NodeType.Data,
                    ExecutionNode => NodeType.Execution,
                    _ => 0,
                };

                ref var u = ref nodeMap.AddUnique(n.Key.GetInstanceID());
                u.Type = type;
                blobBuilder.SetPointer(ref u.Node, ref UnsafeUtility.AsRef<Header>(n.Value.ToPointer()));
            }
        }

        private static unsafe void AssignDebug(ref BlobBuilder blobBuilder, ref GraphData graph, GraphBuildState graphState)
        {
            var index = 0;
            var debugDataArray = blobBuilder.Allocate(ref graph.DebugData, graphState.DebugDataNodes.Count);
            foreach (var d in graphState.DebugDataNodes)
            {
                blobBuilder.SetPointer(ref debugDataArray[index++], ref UnsafeUtility.AsRef<DataHeader>(d.Value.ToPointer()));
            }

            index = 0;
            var debugExecuteArray = blobBuilder.Allocate(ref graph.DebugExecution, graphState.DebugExecuteNodes.Count);
            foreach (var d in graphState.DebugExecuteNodes)
            {
                blobBuilder.SetPointer(ref debugExecuteArray[index++], ref UnsafeUtility.AsRef<ExecutionHeader>(d.Value.ToPointer()));
            }
        }

        private TInputNode GetInput<TInputNode>(GraphBuildState state)
            where TInputNode : InputNodeElementBase
        {
            if (!state.GraphViewCache.TryGetValue(this, out var view))
            {
                // TODO ok this is gross
                state.GraphViewCache[this] = view = new GraphViewBase<GraphAsset>(this);
            }

            // We don't want inherited nodes
            var models = view.nodes.OfType<TInputNode>().ToArray();
            if (models.Length > 1)
            {
                Debug.LogError($"More than 1 {nameof(TInputNode)}");
                return null;
            }

            if (models.Length == 0)
            {
                return null;
            }

            return models[0];
        }

        private INodeElement[] GetAllNodes(GraphBuildState state)
        {
            // TODO ok this is gross
            if (!state.GraphViewCache.TryGetValue(this, out var view))
            {
                state.GraphViewCache[this] = view = new GraphViewBase<GraphAsset>(this);
            }

            // We don't want inherited nodes
            return view.nodes.OfType<INodeElement>().ToArray();
        }
    }

    [Serializable]
    public class GraphSerializedData
    {
        public List<BaseNode> Nodes = new();
        public List<EdgeSerializedData> Edges = new();
    }

    [Serializable]
    public struct EdgeSerializedData : IEquatable<EdgeSerializedData>
    {
        public string InputPort;
        public BaseNode Input;

        public string OutputPort;
        public BaseNode Output;

        public EdgeSerializedData(Edge edge)
        {
            this.InputPort = ((GraphPort)edge.input).ID;
            this.Input = ((INodeElement)edge.input.node).Data;
            this.OutputPort = ((GraphPort)edge.output).ID;
            this.Output = ((INodeElement)edge.output.node).Data;
        }

        public bool Equals(EdgeSerializedData other)
        {
            return this.InputPort == other.InputPort && Equals(this.Input, other.Input) && this.OutputPort == other.OutputPort &&
                Equals(this.Output, other.Output);
        }

        public override bool Equals(object obj)
        {
            return obj is EdgeSerializedData other && this.Equals(other);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                var hashCode = this.InputPort != null ? this.InputPort.GetHashCode() : 0;
                hashCode = (hashCode * 397) ^ (this.Input != null ? this.Input.GetHashCode() : 0);
                hashCode = (hashCode * 397) ^ (this.OutputPort != null ? this.OutputPort.GetHashCode() : 0);
                hashCode = (hashCode * 397) ^ (this.Output != null ? this.Output.GetHashCode() : 0);
                return hashCode;
            }
        }
    }
}