// <copyright file="ExecutionMultiDataNodeEditor.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Editor
{
    using BovineLabs.Grove.Authoring.Nodes;
    using UnityEditor;
    using UnityEditor.UIElements;
    using UnityEngine.UIElements;

    [CustomEditor(typeof(ExecutionMultiDataNode<>), true)]
    public class ExecutionMultiDataNodeEditor : NamedNodeEditor
    {
        private SerializedProperty? dataProperty;
        private SerializedProperty? executionProperty;
        private PropertyField? dataField;

        /// <inheritdoc />
        protected override bool IncludeScript => false;

        protected override VisualElement? CreateElement(SerializedProperty property)
        {
            switch (property.name)
            {
                case "Data":
                    this.dataProperty = property;
                    this.dataField = CreatePropertyField(property);
                    this.dataField.RegisterCallback<GeometryChangedEvent>(this.ListCallback);
                    return this.dataField;

                case "ExecutionCount":

                    this.executionProperty = property;
                    var executionCount = CreatePropertyField(property);
                    executionCount.style.display = DisplayStyle.None;
                    executionCount.RegisterValueChangeCallback(this.ExecutionCountChanged);
                    return executionCount;

                default:
                    return base.CreateElement(property);
            }
        }

        protected override void PostElementCreation(VisualElement root, bool createdElements)
        {
            base.PostElementCreation(root, createdElements);

            this.Rebuild();
        }

        private void ExecutionCountChanged(SerializedPropertyChangeEvent evt)
        {
            this.Rebuild();
        }

        private void ListCallback(GeometryChangedEvent evt)
        {
            var listView = this.dataField!.Q<ListView>();
            if (listView == null)
            {
                return;
            }

            this.dataField!.UnregisterCallback<GeometryChangedEvent>(this.ListCallback);

            listView.showBoundCollectionSize = false;
            listView.showAddRemoveFooter = false;
            listView.reorderable = false;
        }

        private void Rebuild()
        {
            if (this.dataProperty == null || this.executionProperty == null)
            {
                return;
            }

            if (this.dataProperty.arraySize == this.executionProperty.intValue)
            {
                return;
            }

            this.dataProperty.arraySize = this.executionProperty.intValue;
            this.dataProperty.serializedObject.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
