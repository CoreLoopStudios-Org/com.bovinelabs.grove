// <copyright file="DataHeader.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Core
{
    using System.Diagnostics.CodeAnalysis;
    using JetBrains.Annotations;

    /// <summary> The common header for all data. </summary>
    /// <typeparam name="T"> The return data type. </typeparam>
    [SuppressMessage("ReSharper", "UnusedTypeParameter", Justification = "Ensures type safety")]
    public struct DataHeader<T> : INode
        where T : unmanaged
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

    public struct DataHeader
    {
        /// <summary> The unique data type. </summary>
        [UsedImplicitly]
        public int Type;

        [UsedImplicitly]
        internal int TypeHash;
    }
}
