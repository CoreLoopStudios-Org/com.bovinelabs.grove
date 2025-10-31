// <copyright file="ExecutionMultiNodeEditor.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Editor
{
    using BovineLabs.Grove.Authoring.Nodes;
    using UnityEditor;
    using UnityEngine.UIElements;

    [CustomEditor(typeof(ExecutionMultiNode), true, isFallback = true)]
    public class ExecutionMultiNodeEditor : NamedNodeEditor
    {
        private SerializedProperty? dataProperty;
        private SerializedProperty? executionProperty;

        /// <inheritdoc />
        protected override bool IncludeScript => false;

        protected override VisualElement? CreateElement(SerializedProperty property)
        {
            return property.name switch
            {
                "ExecutionCount" => null,
                _ => base.CreateElement(property),
            };
        }
    }
}
