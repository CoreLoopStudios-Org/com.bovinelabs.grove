// <copyright file="GraphInspectorEditor.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Editor
{
    using BovineLabs.Core.Editor.Helpers;
    using BovineLabs.Core.Editor.Inspectors;
    using BovineLabs.Core.Extensions;
    using BovineLabs.Grove.Authoring.Views;
    using UnityEditor;
    using UnityEditor.UIElements;
    using UnityEngine;
    using UnityEngine.UIElements;
    using Object = UnityEngine.Object;

    [CustomEditor(typeof(GraphInspector))]
    public class GraphInspectorEditor : ElementEditor
    {
        private GraphInspector? graphInspector;

        protected override bool IncludeScript => false;

        protected override VisualElement? CreateElement(SerializedProperty property)
        {
            if (property.name == nameof(GraphInspector.Data))
            {
                if (property.objectReferenceValue == null)
                {
                    return null;
                }

                var labelField = new Label(FormatName(property.objectReferenceValue))
                {
                    style =
                    {
                        fontSize = 18,
                        unityFontStyleAndWeight = FontStyle.Bold,
                    },
                };

                this.Parent.Add(labelField);

                var editor = CreateEditor(property.objectReferenceValue);
                if (editor && editor.GetType().Name != "GenericInspector")
                {
                    var root = editor.CreateInspectorGUI();
                    if (root != null)
                    {
                        foreach (var pf in root.Query<PropertyField>().ToList())
                        {
                            // We need to register child properties as well so not using RegisterValueChangeCallback
                            pf.RegisterCallback<SerializedPropertyChangeEvent, GraphInspectorEditor>(ChangedCallback, this);
                        }

                        return root;
                    }
                }

                var so2 = new SerializedObject(property.objectReferenceValue);

                foreach (var property2 in SerializedHelper.IterateAllChildren(so2, false))
                {
                    var element = CreatePropertyField(property2);

                    // We need to register child properties as well so not using RegisterValueChangeCallback
                    element.RegisterCallback<SerializedPropertyChangeEvent, GraphInspectorEditor>(ChangedCallback, this);

                    this.Parent.Add(element);
                }

                return null;
            }

            return base.CreateElement(property);
        }

        private static void ChangedCallback(SerializedPropertyChangeEvent evt, GraphInspectorEditor userArgs)
        {
            userArgs.Changed();
        }

        protected override void PostElementCreation(VisualElement root, bool createdElements)
        {
            this.graphInspector = (GraphInspector)this.serializedObject.targetObject;
        }

        private static string FormatName(Object obj)
        {
            var n = obj.GetType().Name;
            if (n.EndsWith("Node"))
            {
                n = n[..^"Node".Length];
            }

            return n.ToSentence();
        }

        private void Changed()
        {
            if (this.graphInspector && this.graphInspector.Data)
            {
                this.graphInspector.Changed();
            }
        }
    }
}
