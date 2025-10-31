// <copyright file="ILinkedGraphs.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Authoring.Nodes
{
    using System.Collections.Generic;

    public interface ILinkedGraphs<out TAsset>
        where TAsset : GraphAsset
    {
        IEnumerable<TAsset> LinkedGraphs { get; }
    }
}
