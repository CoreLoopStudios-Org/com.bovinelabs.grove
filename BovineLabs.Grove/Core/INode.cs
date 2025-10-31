// <copyright file="INode.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Core
{
    public interface INode
    {
        /// <summary> Gets or sets the unique type. </summary>
        int Type { get; set; }

        int TypeHash { get; set; }
    }
}
