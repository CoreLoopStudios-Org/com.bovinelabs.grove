// <copyright file="ExecutionNode.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Authoring.Nodes
{
    using System.Linq;
    using BovineLabs.Grove.Core;
    using BovineLabs.Grove.Executions;
    using Unity.Collections.LowLevel.Unsafe;
    using Unity.Entities;
    using UnityEditor;
    using UnityEditor.Experimental.GraphView;
    using UnityEngine;
    using UnityEngine.UIElements;

    public abstract class ExecutionNode : NamedNode
    {
        [HideInInspector]
        public bool SwapInput;

        public override string[] DefaultPrefixRemoval { get; } = { "Execution", "Execute", "Action" };
    }

    public abstract class ExecutionNodeElement : NamedNodeElement<ExecutionHeader>
    {
        private readonly ExecutionNode node;
        private GraphPort inputPort;

        protected ExecutionNodeElement(ExecutionNode node)
            : base(node)
        {
            this.node = node;
        }

        protected virtual Port.Capacity InputPortCapacity => Port.Capacity.Multi;

        public override void BuildContextualMenu(ContextualMenuPopulateEvent evt)
        {
            evt.menu.AppendAction("Reverse Input", this.InvertInput, this.InvertInputStatus);
            evt.menu.AppendSeparator();

            base.BuildContextualMenu(evt);
        }

        public void CreateNode(ref BlobBuilder builder, ref BlobPtr<ExecutionHeader> ptr, GraphBuildState state)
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

        /// <inheritdoc/>
        protected override void OnDefineNode()
        {
            this.inputPort = this.CreateInputPort();
        }

        protected virtual GraphPort CreateInputPort()
        {
            return this.AddInputPort("Input", "Input", this.InputPortCapacity, typeof(ExecutionPort));
        }

        public override void OnInputPortAdded()
        {
            base.OnInputPortAdded();

            if (this.node.SwapInput)
            {
                this.inputPort?.BringToFront();
            }
        }

        protected virtual void InvertInput(DropdownMenuAction obj)
        {
            this.node.SwapInput = !this.node.SwapInput;

            if (this.node.SwapInput)
            {
                this.inputPort.BringToFront();
            }
            else
            {
                this.inputPort.SendToBack();
            }
        }

        /// <summary> Creates a link to another asset. </summary>
        /// <param name="builder"> The blob builder. </param>
        /// <param name="state"> The current state. </param>
        /// <param name="assetLink"> The asset to link to. </param>
        /// <param name="execution"> The execution PTR the link is created for. </param>
        /// <typeparam name="TAsset"> The asset type. </typeparam>
        /// <typeparam name="TInputNode"> The type of input node to link to. </typeparam>
        protected unsafe void LinkToAsset<TAsset, TInputNode>(
            ref BlobBuilder builder, GraphBuildState state, TAsset assetLink, ref BlobPtr<ExecutionHeader> execution)
            where TAsset : GraphAsset
            where TInputNode : InputNodeElementBase
        {
            if (!assetLink)
            {
                NodeUtil.AllocateDefaultExecution(ref builder, ref execution);
                return;
            }

            var newState = state.Clone();

            if (!state.PushLoopCheck(this.GraphView.GraphAsset))
            {
                NodeUtil.AllocateDefaultExecution(ref builder, ref execution);
                return;
            }

            var result = assetLink.Create<TInputNode>(ref execution, ref builder, newState);

            state.RemoveLoopCheck(this.GraphView.GraphAsset);

            if (!result)
            {
                NodeUtil.AllocateDefaultExecution(ref builder, ref execution);
                return;
            }

            foreach (var (key, value) in newState.OutputLinks)
            {
                var globalId = GlobalObjectId.GetGlobalObjectIdSlow(key.Data).ToString();
                var port = this.OutputPorts().FirstOrDefault(o => o.ID == globalId);
                var nodes = port == null ? null : NodeUtil.GetOutputExecutionNodes(port).ToArray();

                foreach (var nodePtr in value)
                {
                    ref var action = ref UnsafeUtility.AsRef<GraphLinkData>(nodePtr.ToPointer());
                    NodeUtil.AllocateExecution(ref builder, ref action.Executions, state, nodes);
                }
            }
        }

        private DropdownMenuAction.Status InvertInputStatus(DropdownMenuAction arg)
        {
            // TODO
            return DropdownMenuAction.Status.Normal;
        }
    }

    public abstract class ExecutionNodeElement<TExecution> : ExecutionNodeElement
        where TExecution : unmanaged
    {
        private readonly ExecutionNode node;

        protected ExecutionNodeElement(ExecutionNode node)
            : base(node)
        {
            this.node = node;
        }

        protected sealed override unsafe void Create(ref BlobBuilder builder, ref BlobPtr<ExecutionHeader> ptr, GraphBuildState state)
        {
            if (state.TryGetNode(this.node, out var intPtr))
            {
                builder.SetPointer(ref ptr, ref UnsafeUtility.AsRef<ExecutionHeader>(intPtr.ToPointer()));
                return;
            }

            ref var execution = ref Allocate<TExecution>(ref builder, ref ptr, this.node.GetNodeType());
            state.AddNode(this.node, ref execution.Header);
            state.AddExecutionNode<TExecution>(this.node, ref execution.Header);
            this.Init(ref builder, ref execution.Value, state);
        }

        protected abstract void Init(ref BlobBuilder builder, ref TExecution execution, GraphBuildState state);
    }
}
