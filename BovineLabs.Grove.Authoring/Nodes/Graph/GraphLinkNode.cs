// <copyright file="GraphLinkNode.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Authoring.Nodes.Graph
{
    using System.Collections.Generic;
    using System.Linq;
    using BovineLabs.Core.Collections;
    using BovineLabs.Grove;
    using BovineLabs.Grove.Executions;
    using Unity.Entities;
    using UnityEditor;
    using UnityEditor.Experimental.GraphView;
    using UnityEngine;
    using UnityEngine.Pool;
    using UnityEngine.UIElements;

    [Node((int)ExecutionType.GraphLink, typeof(ICoreNode))]
    public abstract class GraphLinkNode<TAsset> : ExecutionNode, ILinkedGraphs<TAsset>
        where TAsset : GraphAsset
    {
        public TAsset Link;

        public IEnumerable<TAsset> LinkedGraphs => new[] { this.Link };

        /// <inheritdoc/>
        public override void AddDependencies(IBaker baker, HashSet<Object> visited)
        {
            base.AddDependencies(baker, visited);
            GraphBaker.AddGraphDependencies(baker, this.Link, visited);
        }

        /// <inheritdoc/>
        protected sealed override INodeElement CreateElement()
        {
            return new GraphLinkNodeElement<TAsset>(this);
        }
    }

    public sealed class GraphLinkNodeElement<TAsset> : ExecutionNodeElement<GraphLinkData>
        where TAsset : GraphAsset
    {
        private readonly GraphLinkNode<TAsset> data;
        private readonly List<GraphPort> ports = new();
        private TAsset oldAsset;

        public GraphLinkNodeElement(GraphLinkNode<TAsset> data)
            : base(data)
        {
            this.data = data;

            var nodeBorder = this.Q("node-border");
            nodeBorder.style.borderBottomColor = Color.white;
            nodeBorder.style.borderLeftColor = Color.white;
            nodeBorder.style.borderTopColor = Color.white;
            nodeBorder.style.borderRightColor = Color.white;
        }

        public override void BuildContextualMenu(ContextualMenuPopulateEvent evt)
        {
            evt.menu.AppendAction("Open Graph", this.OpenGraph);
            evt.menu.AppendSeparator();

            base.BuildContextualMenu(evt);
        }

        /// <inheritdoc />
        public override void RefreshSerializedData()
        {
            base.RefreshSerializedData();

            if (this.oldAsset != this.data.Link)
            {
                using var pool = ListPool<GraphElement>.Get(out var toDeleteList);

                foreach (var port in this.ports)
                {
                    NodeUtil.AddPortAndConnectionsElements(toDeleteList, port);
                }

                this.GraphView.DeleteElements(toDeleteList);

                this.ports.Clear();

                this.DefineOutput();
                this.RefreshPorts();
            }
        }

        /// <inheritdoc />
        protected override void OnDefineNode()
        {
            base.OnDefineNode();
            this.DefineOutput();
        }

        /// <inheritdoc />
        protected override void Init(ref BlobBuilder builder, ref GraphLinkData execution, GraphBuildState state)
        {
            this.LinkToAsset<TAsset, GraphInputNodeElement>(ref builder, state, this.data.Link, ref execution.Executions);
        }

        private void DefineOutput()
        {
            this.oldAsset = this.data.Link;

            if (this.data.Link == null)
            {
                return;
            }

            var path = AssetDatabase.GetAssetPath(this.data.Link);
            var childAssets = AssetDatabase.LoadAllAssetRepresentationsAtPath(path);

            foreach (var output in childAssets.OfType<GraphOutputNode>().OrderBy(o => o.Bounds.y))
            {
                var globalId = GlobalObjectId.GetGlobalObjectIdSlow(output);
                this.ports.Add(this.AddOutputExecutionPort(output.Name, $"{globalId.ToString()}"));
            }
        }

        private void OpenGraph(DropdownMenuAction obj)
        {
            if (this.data.Link == null)
            {
                return;
            }

            if (this.GraphView.EditorWindow is IGraphEditor<TAsset> window)
            {
                window.Load(this.data.Link);
            }
        }
    }
}