// <copyright file="StateSelectNodeEditor.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Editor
{
    using BovineLabs.Grove.Authoring.Nodes.States;
    using UnityEditor;
    using UnityEditor.UIElements;
    using UnityEngine.UIElements;

    [CustomEditor(typeof(StateSelectNode<>), true)]
    public class StateSelectNodeEditor : NamedNodeEditor
    {
        private PropertyField? stateField;

        /// <inheritdoc />
        protected override bool IncludeScript => false;

        protected override VisualElement? CreateElement(SerializedProperty property)
        {
            switch (property.name)
            {
                case "States":
                    this.stateField = CreatePropertyField(property);
                    this.stateField.RegisterCallback<GeometryChangedEvent>(this.ListCallback);
                    return this.stateField;
                default:
                    return base.CreateElement(property);
            }
        }

        private void ListCallback(GeometryChangedEvent evt)
        {
            var listView = this.stateField!.Q<ListView>();
            if (listView == null)
            {
                return;
            }

            this.stateField!.UnregisterCallback<GeometryChangedEvent>(this.ListCallback);

            listView.showBoundCollectionSize = false;
            listView.showAddRemoveFooter = false;
            listView.reorderable = false;
        }
    }
}
