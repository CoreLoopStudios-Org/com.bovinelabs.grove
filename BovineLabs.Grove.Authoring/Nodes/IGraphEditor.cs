// <copyright file="IGraphEditor.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Authoring.Nodes
{
    public interface IGraphEditor<in TAsset>
        where TAsset : GraphAsset
    {
        void Load(TAsset assetToLoad);
    }
}
