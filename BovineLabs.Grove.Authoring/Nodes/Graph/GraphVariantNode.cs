// <copyright file="GraphVariantNode.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Authoring.Nodes.Graph
{
    using System.Collections.Generic;
    using System.Linq;
    using BovineLabs.Grove.Core;
    using BovineLabs.Grove;
    using Unity.Entities;
    using UnityEngine;
    using UnityEngine.UIElements;

    [Node((int)ExecutionType.Default, typeof(ICoreNode))]
    public sealed class GraphVariantNode : ExecutionNode
    {
        [HideInInspector]
        public int VariantCount = 2;

        public int Default;

        /// <inheritdoc/>
        protected override INodeElement CreateElement()
        {
            return new GraphVariantNodeElement(this);
        }
    }

    public sealed class GraphVariantNodeElement : ExecutionNodeElement
    {
        public const string ActionPrefix = "Execution";

        private readonly GraphVariantNode data;
        private readonly List<GraphPort> ports = new();

        public GraphVariantNodeElement(GraphVariantNode data)
            : base(data)
        {
            this.data = data;
        }

        /// <inheritdoc/>
        public override void BuildContextualMenu(ContextualMenuPopulateEvent evt)
        {
            evt.menu.AppendAction("Add Port", this.AddPort);
            evt.menu.AppendAction("Remove Port", this.RemovePort, this.RemovePortStatus);
            evt.menu.AppendSeparator();

            base.BuildContextualMenu(evt);
        }

        /// <inheritdoc/>
        protected override void Create(ref BlobBuilder builder, ref BlobPtr<ExecutionHeader> ptr, GraphBuildState state)
        {
            var nodes = this.GetVariantNodes(state);
            NodeUtil.AllocateExecution(ref builder, ref ptr, state, nodes);
        }

        /// <inheritdoc/>
        protected override void OnDefineNode()
        {
            base.OnDefineNode();

            for (var i = 0; i < this.data.VariantCount; i++)
            {
                var actionPort = this.AddOutputExecutionPort("Action", $"{ActionPrefix}{i}");
                this.ports.Add(actionPort);
            }
        }

        private ExecutionNodeElement[] GetVariantNodes(GraphBuildState state)
        {
            if (!state.Variants.TryGetValue(this.data, out var variant))
            {
                variant = this.data.Default;
            }

            if (variant < 0 || variant >= this.data.VariantCount)
            {
                Debug.LogWarning($"Variant {variant} is out of range for {this.data}");
                return null;
            }

            return NodeUtil.GetOutputExecutionNodes(this.ports[variant]).ToArray();
        }

        private void AddPort(DropdownMenuAction dropdownMenuAction)
        {
            this.data.VariantCount++;

            var actionPort = this.AddOutputExecutionPort("Action", $"{ActionPrefix}{this.data.VariantCount - 1}");
            this.ports.Add(actionPort);
        }

        private void RemovePort(DropdownMenuAction dropdownMenuAction)
        {
            if (this.data.VariantCount <= 2)
            {
                return;
            }

            this.data.VariantCount--;

            var portToRemove = this.ports[^1];
            this.ports.RemoveAt(this.ports.Count - 1);

            this.RemovePort(portToRemove);
        }

        private DropdownMenuAction.Status RemovePortStatus(DropdownMenuAction arg)
        {
            return this.data.VariantCount > 2 ? DropdownMenuAction.Status.Normal : DropdownMenuAction.Status.Disabled;
        }
    }
}
