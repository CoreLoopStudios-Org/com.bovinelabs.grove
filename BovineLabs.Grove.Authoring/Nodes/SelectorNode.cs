// <copyright file="SelectorNode.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Authoring.Nodes
{
    using System.Collections.Generic;
    using System.Linq;
    using BovineLabs.Grove.Core;
    using Unity.Entities;
    using UnityEngine;
    using UnityEngine.UIElements;

    public abstract class SelectorNode : ExecutionNode
    {
        [HideInInspector]
        public int ScorerCount = 1;

        public override string[] DefaultPrefixRemoval { get; } = { "Selector" };
    }

    public abstract class SelectorNodeElement<TExecution> : ExecutionNodeElement<TExecution>
        where TExecution : unmanaged
    {
        private const string ScorePrefix = "Data";
        private const string ExecutionPrefix = "Execution";
        private readonly SelectorNode data;

        private readonly List<(GraphPort, GraphPort)> ports = new();
        private GraphPort thresholdPort;
        private GraphPort defaultPort;
        private GraphPort hiddenPort;

        protected SelectorNodeElement(SelectorNode data)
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

            this.hiddenPort = this.AddOutputHiddenPort();

            for (var i = 0; i < this.data.ScorerCount - 1; i++)
            {
                var scorePort = this.AddInputDataPort<float>("Score", $"{ScorePrefix}{i}");
                var executionPort = this.AddOutputExecutionPort("Action", $"{ExecutionPrefix}{i}");

                this.ports.Add((scorePort, executionPort));
            }

            this.thresholdPort = this.AddInputDataPort<float>("Threshold", $"{ScorePrefix}{this.data.ScorerCount - 1}");
            this.defaultPort = this.AddOutputExecutionPort("Default", $"{ExecutionPrefix}{this.data.ScorerCount - 1}");
        }

        public override void OnInputPortAdded()
        {
            this.thresholdPort?.BringToFront();
            this.UpdateThresholdId();

            base.OnInputPortAdded();

            if (this.data.SwapInput)
            {
                this.hiddenPort?.BringToFront();
            }
        }

        public override void OnOutputPortAdded()
        {
            base.OnOutputPortAdded();

            this.defaultPort?.BringToFront();
            this.UpdateDefaultId();

            if (this.data.SwapInput)
            {
                this.hiddenPort?.BringToFront();
            }
        }

        public override void OnInputPortRemoved()
        {
            base.OnInputPortRemoved();
            this.UpdateThresholdId();
        }

        public override void OnOutputPortRemoved()
        {
            base.OnOutputPortRemoved();
            this.UpdateDefaultId();
        }

        protected override void InvertInput(DropdownMenuAction obj)
        {
            base.InvertInput(obj);

            if (this.data.SwapInput)
            {
                this.hiddenPort.BringToFront();
            }
            else
            {
                this.hiddenPort.SendToBack();
            }
        }

        protected void AllocateLinks(
            ref BlobBuilder builder, ref BlobArray<BlobPtr<DataHeader<float>>> qualifiers, ref BlobArray<BlobPtr<ExecutionHeader>> actions,
            GraphBuildState state)
        {
            var threshold = this.InputPorts().First(p => p.portName == "Threshold");
            var defaultAction = this.OutputPorts().First(p => p.portName == "Default");

            // Score should have only 1 connection per port
            var score = this.InputPorts().Where(p => p.portName == "Score").Append(threshold).ToArray();
            var action = this
                .OutputPorts()
                .Where(p => p.portName == "Action")
                .Append(defaultAction)
                .Select(p => NodeUtil.GetOutputExecutionNodes(p).ToArray())
                .ToArray();

            if (score.Length != action.Length)
            {
                Debug.LogError($"Score ({score.Length}) != Action ({action.Length})");
                return;
            }

            var qualifierBlob = builder.Allocate(ref qualifiers, score.Length);

            for (var index = 0; index < score.Length; index++)
            {
                NodeUtil.AllocateDataNode(ref builder, ref qualifierBlob[index], state, score[index]);
            }

            NodeUtil.AllocateExecutions(ref builder, ref actions, state, action);
        }

        private void AddPort(DropdownMenuAction dropdownMenuAction)
        {
            this.data.ScorerCount++;

            var scorePort = this.AddInputDataPort<float>("Score", $"{ScorePrefix}{this.data.ScorerCount - 2}");
            var actionPort = this.AddOutputExecutionPort("Action", $"{ExecutionPrefix}{this.data.ScorerCount - 2}");
            this.ports.Add((scorePort, actionPort));
        }

        private void RemovePort(DropdownMenuAction dropdownMenuAction)
        {
            if (this.data.ScorerCount <= 1)
            {
                return;
            }

            this.data.ScorerCount--;

            var portToRemove = this.ports[^1];
            this.ports.RemoveAt(this.ports.Count - 1);

            this.RemovePort(portToRemove.Item1);
            this.RemovePort(portToRemove.Item2);
        }

        private DropdownMenuAction.Status RemovePortStatus(DropdownMenuAction arg)
        {
            return this.data.ScorerCount > 1 ? DropdownMenuAction.Status.Normal : DropdownMenuAction.Status.Disabled;
        }

        private void UpdateThresholdId()
        {
            if (this.thresholdPort != null)
            {
                this.thresholdPort.ID = $"{ScorePrefix}{this.data.ScorerCount - 1}";
            }
        }

        private void UpdateDefaultId()
        {
            if (this.defaultPort != null)
            {
                this.defaultPort.ID = $"{ExecutionPrefix}{this.data.ScorerCount - 1}";
            }
        }
    }
}
