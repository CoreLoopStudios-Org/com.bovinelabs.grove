// <copyright file="GraphInputNode.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Authoring.Nodes.Graph
{
    using BovineLabs.Grove;

    /// <summary> The default input node providing an entry point into a graph. 1 should always exist. </summary>
    [Node((int)ExecutionType.Default, typeof(ICoreNode))]
    public sealed class GraphInputNode : BaseNode
    {
        protected override INodeElement CreateElement()
        {
            return new GraphInputNodeElement(this);
        }
    }

    public sealed class GraphInputNodeElement : InputNodeElementBase
    {
        private GraphPort output;

        public GraphInputNodeElement(GraphInputNode data)
            : base(data)
        {
            this.title = "Execute";
        }
    }
}
