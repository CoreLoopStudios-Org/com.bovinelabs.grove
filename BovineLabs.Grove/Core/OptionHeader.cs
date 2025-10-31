// <copyright file="OptionHeader.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Core
{
    /// <summary> The common header for all options. </summary>
    public struct OptionHeader : INode
    {
        /// <summary> The unique data type. </summary>
        public int Type;
        internal int TypeHash;

        int INode.Type
        {
            readonly get => this.Type;
            set => this.Type = value;
        }

        int INode.TypeHash
        {
            readonly get => this.TypeHash;
            set => this.TypeHash = value;
        }
    }
}
