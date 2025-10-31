// <copyright file="ExecutionHeader.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Core
{
    /// <summary> The common header for all selectors. </summary>
    public struct ExecutionHeader : INode
    {
        /// <summary> The unique execution type. </summary>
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
