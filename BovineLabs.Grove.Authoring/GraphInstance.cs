// <copyright file="GraphInstance.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Authoring
{
    using System;
    using System.Collections.Generic;
    using BovineLabs.Grove.Authoring.Nodes;
    using BovineLabs.Grove.Authoring.Nodes.Graph;

    [Serializable]
    public class GraphInstance<TA>
        where TA : GraphAsset
    {
        /// <summary> Gets the key to the graph. </summary>
        public TA Asset;

        public List<Variant> Variants = new();

        public List<Instance> InstanceValues = new();
    }

    [Serializable]
    public class Variant
    {
        public GraphVariantNode Node;
        public int Value;
    }

    [Serializable]
    public class Instance
    {
        public BaseNode Node;
        public SerializedValue Serialized;
    }
}