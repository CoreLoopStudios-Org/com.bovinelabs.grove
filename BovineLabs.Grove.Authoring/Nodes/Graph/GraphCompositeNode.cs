// <copyright file="GraphCompositeNode.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Authoring.Nodes.Graph
{
    using System.Collections.Generic;
    using BovineLabs.Grove;
    using BovineLabs.Grove.Executions;
    using Unity.Entities;
    using UnityEngine;
    using UnityEngine.UIElements;

    [Node((int)ExecutionType.Composite, typeof(ICoreNode))]
    public sealed class GraphCompositeNode : ExecutionNode
    {
        [HideInInspector]
        public int ActionCount = 2;

        /// <inheritdoc/>
        protected override INodeElement CreateElement()
        {
            return new GraphCompositeNodeElement(this);
        }
    }

    public sealed class GraphCompositeNodeElement : ExecutionNodeElement<CompositeData>
    {
        private const string ActionPrefix = "Execution";

        private readonly GraphCompositeNode data;
        private readonly List<GraphPort> ports = new();

        public GraphCompositeNodeElement(GraphCompositeNode data)
            : base(data)
        {
            this.data = data;
        }

        public override void BuildContextualMenu(ContextualMenuPopulateEvent evt)
        {
            evt.menu.AppendAction("Add Port", this.AddPort);
            evt.menu.AppendAction("Remove Port", this.RemovePort, this.RemovePortStatus);
            evt.menu.AppendSeparator();

            base.BuildContextualMenu(evt);
        }

        protected override void OnDefineNode()
        {
            base.OnDefineNode();

            for (var i = 0; i < this.data.ActionCount; i++)
            {
                this.ports.Add(this.AddOutputExecutionPort("Action", $"{ActionPrefix}{i}"));
            }
        }

        protected override void Init(ref BlobBuilder builder, ref CompositeData execution, GraphBuildState state)
        {
            this.AllocateExecutions(ref builder, ref execution.Executions, state, ActionPrefix);
        }

        private void AddPort(DropdownMenuAction dropdownMenuAction)
        {
            this.data.ActionCount++;
            this.ports.Add(this.AddOutputExecutionPort("Action", $"{ActionPrefix}{this.data.ActionCount - 1}"));
        }

        private void RemovePort(DropdownMenuAction dropdownMenuAction)
        {
            if (this.data.ActionCount <= 2)
            {
                return;
            }

            this.data.ActionCount--;

            var portToRemove = this.ports[^1];
            this.ports.RemoveAt(this.ports.Count - 1);

            this.RemovePort(portToRemove);
        }

        private DropdownMenuAction.Status RemovePortStatus(DropdownMenuAction arg)
        {
            return this.data.ActionCount > 2 ? DropdownMenuAction.Status.Normal : DropdownMenuAction.Status.Disabled;
        }
    }
}
