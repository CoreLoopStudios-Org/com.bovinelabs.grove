// <copyright file="ValueRefEditor.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Editor
{
    using BovineLabs.Core.Editor.Inspectors;
    using BovineLabs.Grove.Authoring.Variables;
    using UnityEditor;
    using UnityEditor.UIElements;
    using UnityEngine.UIElements;

    [CustomPropertyDrawer(typeof(ValueRef<>))]
    public class ValueRefEditor : ElementProperty
    {
        protected override ParentTypes ParentType => ParentTypes.None;

        protected override bool PreElementCreation(VisualElement root)
        {
            var cache = this.Cache<Cache>();
            cache.DisplayName = this.GetDisplayName(this.RootProperty!);

            return base.PreElementCreation(root);
        }

        protected override VisualElement? CreateElement(SerializedProperty property)
        {
            var cache = this.Cache<Cache>();

            switch (property.name)
            {
                case nameof(ValueRef<float>.UseVariable):
                    cache.UseVariable = property;
                    cache.UseVariableField = CreatePropertyField(property);
                    return null;
                case nameof(ValueRef<float>.ConstantValue):
                    return cache.ConstantValueField = CreatePropertyField(property);
                case nameof(ValueRef<float>.Variable):
                    return cache.VariableValueField = CreatePropertyField(property);
            }

            return base.CreateElement(property);
        }

        protected override void PostElementCreation(VisualElement root, bool createdElements)
        {
            var cache = this.Cache<Cache>();
            UpdateVisibility(cache);
            cache.UseVariableField!.RegisterValueChangeCallback(_ => UpdateVisibility(cache));

            cache.ConstantValueField!.label = cache.DisplayName;
            cache.VariableValueField!.RegisterCallback<GeometryChangedEvent>(_ =>
            {
                // The custom inspector doesn't seem to use the display name being forwarded
                var label = cache.VariableValueField.Q<Label>();
                if (label != null)
                {
                    label.text = cache.DisplayName;
                }
            });

            // Add to end
            cache.UseVariableField!.label = string.Empty;
            root.Add(cache.UseVariableField);

            root.style.flexDirection = FlexDirection.Row;
            cache.ConstantValueField!.style.flexGrow = 1;
            cache.VariableValueField!.style.flexGrow = 1;
        }

        private static void UpdateVisibility(Cache cache)
        {
            var useVariable = cache.UseVariable!.boolValue;
            ElementUtility.SetVisible(cache.ConstantValueField!, !useVariable);
            ElementUtility.SetVisible(cache.VariableValueField!, useVariable);
        }

        private class Cache
        {
            public string DisplayName = string.Empty;

            public SerializedProperty? UseVariable;

            public PropertyField? UseVariableField;
            public PropertyField? ConstantValueField;
            public PropertyField? VariableValueField;
        }
    }
}
