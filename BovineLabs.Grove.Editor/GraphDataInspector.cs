// <copyright file="GraphDataInspector.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Editor
{
    using BovineLabs.Grove;
    using JetBrains.Annotations;
    using Unity.Entities;
    using Unity.Entities.UI;
    using UnityEngine.UIElements;

    [UsedImplicitly]
    internal class GraphDataInspector : PropertyInspector<BlobAssetReference<GraphData>>
    {
        public override VisualElement? Build()
        {
            var target = this.Target;
            if (!target.IsCreated)
            {
                return base.Build();
            }

            ref var graphData = ref target.Value;

            var root = new VisualElement();

            var rootText = new Toggle
            {
                label = "Has Input",
                value = graphData.Root.IsValid,
            };

            var rootNodes = new IntegerField
            {
                label = "Root Node Count",
                value = graphData.RootNodes.Count,
            };

            var nodes = new IntegerField
            {
                label = "Node Count",
                value = graphData.Nodes.Count,
            };

            root.Add(rootText);
            root.Add(rootNodes);
            root.Add(nodes);

            return root;
        }
    }
}
