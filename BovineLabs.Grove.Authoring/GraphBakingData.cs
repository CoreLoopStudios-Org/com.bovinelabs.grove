// <copyright file="GraphBakingData.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Authoring
{
    using System.Collections.Generic;
    using BovineLabs.Grove.Authoring.Nodes;
    using BovineLabs.Grove.Authoring.Nodes.Graph;
    using Unity.Entities;

    [TemporaryBakingType]
    public class GraphBakingData<TA> : IComponentData
        where TA : GraphAsset
    {
        public List<Data> Values;

        public readonly struct Data
        {
            public readonly TA Graph;
            public readonly Dictionary<GraphVariantNode, int> Variants;
            public readonly Dictionary<BaseNode, List<SerializedValue>> InstanceValues;

            public Data(TA graph, Dictionary<GraphVariantNode, int> variants, Dictionary<BaseNode, List<SerializedValue>> instanceValues)
            {
                this.Graph = graph;
                this.Variants = variants;
                this.InstanceValues = instanceValues;
            }
        }
    }
}