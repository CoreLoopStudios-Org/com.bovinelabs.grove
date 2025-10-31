// <copyright file="NodePathAttribute.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Authoring
{
    using System;

    /// <summary> Allows specifying a custom path name for a node. Use / to split. </summary>
    public class NodePathAttribute : Attribute
    {
        public NodePathAttribute(string nodePath)
        {
            this.NodePath = nodePath;
        }

        public string NodePath { get; set; }
    }
}
