// <copyright file="NamedNodeEditor.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Editor
{
    using BovineLabs.Core.Editor.Inspectors;
    using BovineLabs.Grove.Authoring.Nodes;
    using UnityEditor;
    using UnityEngine.UIElements;

    [CustomEditor(typeof(NamedNode), true)]
    public class NamedNodeEditor : ElementEditor
    {
        /// <inheritdoc />
        protected override bool IncludeScript => false;

#if UNITY_LOCALIZATION

        /// <inheritdoc/>
        protected override VisualElement? CreateElement(SerializedProperty property)
        {
            return property.name switch
            {
                "localizedName" => ((NamedNode)this.target).UseLocalizedString ? CreatePropertyField(property) : null,
                _ => base.CreateElement(property),
            };
        }
#endif
    }
}
