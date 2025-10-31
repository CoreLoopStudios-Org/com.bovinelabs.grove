// <copyright file="GraphPassThroughNode.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Authoring.Nodes.Graph
{
    using System.Linq;
    using BovineLabs.Grove.Core;
    using BovineLabs.Grove;
    using Unity.Entities;

    [Node((int)ExecutionType.Default, typeof(ICoreNode))]
    public sealed class GraphPassThroughNode : ExecutionNode
    {
        /// <inheritdoc/>
        protected override INodeElement CreateElement()
        {
            return new GraphPassThroughNodeElement(this);
        }
    }

    public sealed class GraphPassThroughNodeElement : ExecutionNodeElement
    {
        private GraphPort output;

        public GraphPassThroughNodeElement(GraphPassThroughNode data)
            : base(data)
        {
            this.titleContainer.RemoveFromHierarchy();
        }

        protected override bool AllowEmptyName => true;

        /// <inheritdoc/>
        protected override void Create(ref BlobBuilder builder, ref BlobPtr<ExecutionHeader> ptr, GraphBuildState state)
        {
            var nodes = NodeUtil.GetOutputExecutionNodes(this.output).ToArray();
            NodeUtil.AllocateExecution(ref builder, ref ptr, state, nodes);
        }

        /// <inheritdoc/>
        protected override void OnDefineNode()
        {
            base.OnDefineNode();

            this.output = this.AddOutputExecutionPort(string.Empty, "Output");
        }

        /// <inheritdoc/>
        protected override GraphPort CreateInputPort()
        {
            return this.AddInputPort(string.Empty, "Input", this.InputPortCapacity, typeof(ExecutionPort));
        }
    }
}
