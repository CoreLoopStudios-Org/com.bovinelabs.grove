// <copyright file="NodeAttribute.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Authoring.Nodes
{
    using System;

    [AttributeUsage(AttributeTargets.Class)]
    public class NodeAttribute : Attribute
    {
        public NodeAttribute(int nodeType, Type filter)
        {
            this.NodeType = nodeType;
            this.Filter = filter;
        }

        public int NodeType { get; }

        public Type Filter { get; }
    }
}
