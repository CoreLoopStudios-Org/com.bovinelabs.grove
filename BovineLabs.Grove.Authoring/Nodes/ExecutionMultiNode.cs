// <copyright file="ExecutionMultiNode.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Authoring.Nodes
{
    using System;
    using System.Collections.Generic;
    using BovineLabs.Grove.Core;
    using Unity.Entities;
    using UnityEngine.UIElements;

    public abstract class ExecutionMultiNode : ExecutionNode
    {
        public int ExecutionCount = 1;
    }

    [Serializable]
    public abstract class ExecutionMultiNodeElement<TExecution> : ExecutionNodeElement<TExecution>
        where TExecution : unmanaged
    {
        private const string ActionPrefix = "Execution";
        private readonly ExecutionMultiNode data;

        private List<GraphPort> ports = new();

        protected ExecutionMultiNodeElement(ExecutionMultiNode data)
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

        /// <inheritdoc />
        protected override void OnDefineNode()
        {
            base.OnDefineNode();

            for (var i = 0; i < this.data.ExecutionCount; i++)
            {
                var executionPort = this.AddOutputExecutionPort(this.GetPortName(i), $"{ActionPrefix}{i}");
                this.ports.Add(executionPort);
            }
        }

        protected void AllocateLinks(ref BlobBuilder builder, ref BlobArray<BlobPtr<ExecutionHeader>> executions, GraphBuildState state)
        {
            this.AllocateExecutions(ref builder, ref executions, state, ActionPrefix);
        }

        protected virtual string GetPortName(int index)
        {
            return "Action";
        }

        protected virtual void OnPortAdded()
        {
        }

        protected virtual void OnPortRemoved()
        {
        }

        private void AddPort(DropdownMenuAction dropdownMenuAction)
        {
            this.data.ExecutionCount++;

            var executionPort = this.AddOutputExecutionPort(this.GetPortName(this.data.ExecutionCount - 1), $"{ActionPrefix}{this.data.ExecutionCount - 1}");
            this.ports.Add(executionPort);

            this.OnPortAdded();
        }

        private void RemovePort(DropdownMenuAction dropdownMenuAction)
        {
            if (this.data.ExecutionCount <= 1)
            {
                return;
            }

            this.data.ExecutionCount--;

            var portToRemove = this.ports[^1];
            this.ports.RemoveAt(this.ports.Count - 1);
            this.RemovePort(portToRemove);

            this.OnPortAdded();
        }

        private DropdownMenuAction.Status RemovePortStatus(DropdownMenuAction arg)
        {
            return this.data.ExecutionCount > 1 ? DropdownMenuAction.Status.Normal : DropdownMenuAction.Status.Disabled;
        }
    }
}
