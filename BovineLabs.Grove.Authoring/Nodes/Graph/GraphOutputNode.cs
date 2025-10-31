// <copyright file="GraphOutputNode.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Authoring.Nodes.Graph
{
    using System;
    using System.Collections.Generic;
    using BovineLabs.Grove;
    using BovineLabs.Grove.Executions;
    using Unity.Collections.LowLevel.Unsafe;
    using Unity.Entities;
    using UnityEditor.Experimental.GraphView;

    [Node((int)ExecutionType.GraphLink, typeof(ICoreNode))]
    public sealed class GraphOutputNode : ExecutionNode
    {
        /// <inheritdoc/>
        protected override INodeElement CreateElement()
        {
            return new GraphOutputNodeElement(this);
        }
    }

    public sealed class GraphOutputNodeElement : ExecutionNodeElement<GraphLinkData>
    {
        public GraphOutputNodeElement(GraphOutputNode data)
            : base(data)
        {
        }

        /// <inheritdoc />
        protected override Port.Capacity InputPortCapacity => Port.Capacity.Multi;

        /// <inheritdoc />
        protected override unsafe void Init(ref BlobBuilder builder, ref GraphLinkData execution, GraphBuildState state)
        {
            if (!state.OutputLinks.TryGetValue(this, out var links))
            {
                state.OutputLinks[this] = links = new List<IntPtr>();
            }

            links.Add((IntPtr)UnsafeUtility.AddressOf(ref execution));
        }
    }
}
