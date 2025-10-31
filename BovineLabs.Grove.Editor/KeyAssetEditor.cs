// <copyright file="KeyAssetEditor.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Editor
{
    using BovineLabs.Core.Editor.Inspectors;
    using BovineLabs.Grove.Authoring.Nodes.States;
    using UnityEditor;

    [CustomPropertyDrawer(typeof(StateSelectNode<>.KeyAsset), true)]
    public class KeyAssetEditor : ElementProperty
    {
        protected override string GetDisplayName(SerializedProperty property)
        {
            var identifier = property.FindPropertyRelative("Identifier");
            var name = identifier.Copy().FindPropertyRelative("Name").stringValue;
            var value = identifier.Copy().FindPropertyRelative("Value").intValue;
            return $" ({value}) {name}";
        }
    }
}



