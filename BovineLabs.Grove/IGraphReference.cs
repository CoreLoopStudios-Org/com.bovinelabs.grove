// <copyright file="IGraphReference.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove
{
    using Unity.Entities;

    public interface IGraphReference
    {
        ref BlobAssetReference<GraphData> GraphRef { get; }
    }
}
