// <copyright file="GraphAssetEditor.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Editor
{
    using BovineLabs.Core.Editor.Inspectors;
    using BovineLabs.Grove.Authoring;
    using UnityEditor;

    [CustomEditor(typeof(GraphAsset), editorForChildClasses: true)]
    [CanEditMultipleObjects]
    public class GraphAssetEditor : ElementEditor
    {
    }
}