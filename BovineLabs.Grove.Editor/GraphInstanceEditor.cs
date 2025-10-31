// <copyright file="GraphInstanceEditor.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Editor
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Reflection;
    using BovineLabs.Core.Editor.Helpers;
    using BovineLabs.Core.Editor.Inspectors;
    using BovineLabs.Core.Editor.SearchWindow;
    using BovineLabs.Core.Editor.UI;
    using BovineLabs.Grove.Authoring;
    using BovineLabs.Grove.Authoring.Nodes;
    using BovineLabs.Grove.Authoring.Nodes.Graph;
    using UnityEditor;
    using UnityEditor.UIElements;
    using UnityEngine;
    using UnityEngine.Pool;
    using UnityEngine.UIElements;
    using Object = UnityEngine.Object;

    public abstract class GraphInstanceEditor<TA> : ElementProperty
        where TA : GraphAsset
    {
        /// <inheritdoc/>
        protected override string GetDisplayName(SerializedProperty property)
        {
            var graph = property.FindPropertyRelative(nameof(GraphInstance<TA>.Asset)).objectReferenceValue;
            return graph ? graph.name : "Null";
        }

        /// <inheritdoc/>
        protected override VisualElement? CreateElement(SerializedProperty property)
        {
            var cache = this.Cache<Cache>();

            switch (property.name)
            {
                case nameof(GraphInstance<TA>.Asset):
                {
                    cache.AssetProperty = property;
                    cache.AssetField = CreatePropertyField(property);
                    return cache.AssetField;
                }

                case nameof(GraphInstance<TA>.Variants):
                {
                    cache.VariantProperty = property;
                    cache.VariantParent = new Foldout { text = "Variants" };
                    return cache.VariantParent;
                }

                case nameof(GraphInstance<TA>.InstanceValues):
                {
                    cache.InstanceProperty = property;
                    cache.InstanceParent = new Foldout { text = "Instance Values" };
                    return cache.InstanceParent;
                }
            }

            return base.CreateElement(property);
        }

        /// <inheritdoc/>
        protected override void PostElementCreation(VisualElement root, bool createdElements)
        {
            var cache = this.Cache<Cache>();
            cache.SerializedObject = this.SerializedObject;

            var target = this.SerializedObject.targetObject as MonoBehaviour;

            PrefabRevertManager.Subscribe(this.SerializedObject, obj =>
            {
                if (target != null && target.gameObject == obj)
                {
                    BuildUI(cache);
                }
            });

            BuildUI(cache);
            cache.AssetField!.RegisterValueChangeCallback(_ => BuildUI(cache));
        }

        private static void BuildUI(Cache cache)
        {
            cache.SerializedObject!.Update();

            if (cache.Asset != null)
            {
                cache.VariantParent!.Clear();
                cache.InstanceParent!.Clear();

                CheckForMissingNodes(cache.Asset, cache.VariantProperty!);

                CreateVariantElements(cache.VariantProperty!, cache.VariantParent!);
                CreateInstanceElement(cache.Asset, cache.InstanceProperty!, cache.InstanceParent!);

                ElementUtility.SetVisible(cache.VariantParent!, cache.VariantParent.childCount > 0);
                ElementUtility.SetVisible(cache.InstanceParent!, cache.InstanceParent.childCount > 0);
            }
            else
            {
                ElementUtility.SetVisible(cache.VariantParent!, false);
                ElementUtility.SetVisible(cache.InstanceParent!, false);
            }
        }

        private static void CreateVariantElements(SerializedProperty variantProperty, Foldout variantParent)
        {
            for (var i = 0; i < variantProperty.arraySize; i++)
            {
                var child = variantProperty.GetArrayElementAtIndex(i).Copy();
                var childProperty = CreateVariant(child);
                variantParent.Add(childProperty);
            }
        }

        private static void CreateInstanceElement(TA asset, SerializedProperty instanceProperty, Foldout instanceParent)
        {
            var instanceItems = new List<SearchView.Item>();
            PopulateItems(asset, instanceItems, new Uniqueness());
            instanceItems.Sort(new SortByPath());

            var overrides = CreateExistingOverrides(instanceProperty, instanceItems);

            var listView = new ListView(overrides)
            {
                showBorder = true,
                reorderable = true,
                reorderMode = ListViewReorderMode.Animated,
                showAddRemoveFooter = true,
                showBoundCollectionSize = false,
                virtualizationMethod = CollectionVirtualizationMethod.DynamicHeight,
                makeItem = () =>
                {
                    var itemParent = new VisualElement();
                    var labelField = new Label("Header") { style = { unityFontStyleAndWeight = FontStyle.Bold } };
                    itemParent.Add(labelField);
                    var objectField = new ObjectField { label = "Node" };
                    objectField.AddToClassList(ObjectField.alignedFieldUssClassName);
                    objectField.SetEnabled(false);
                    itemParent.Add(objectField);
                    return itemParent;
                },
                bindItem = (element, i) =>
                {
                    const string rootName = "RootInspector";

                    var data = overrides[i];

                    var header = data.OriginalNode is NamedNode namedNode && !string.IsNullOrWhiteSpace(namedNode.Name)
                        ? namedNode.Name
                        : data.OriginalNode.name;

                    element.Q<Label>().text = header;
                    element.Q<ObjectField>().value = data.OriginalNode;

                    // remove any existing field
                    var existing = element.Q<VisualElement>(name: rootName);
                    if (existing != null)
                    {
                        element.Remove(existing);
                    }

                    var editor = Editor.CreateEditor(data.CloneNode);
                    var clone = editor.serializedObject;

                    // Write existing value
                    {
                        var property = instanceProperty.GetArrayElementAtIndex(i);
                        var readFrom = property.FindPropertyRelative(nameof(Instance.Serialized));
                        SerializedValue.DeserializeFromSerializedValueProperty(readFrom, clone);

                        clone.ApplyModifiedPropertiesWithoutUndo();
                        clone.Update();
                    }

                    var gui = editor.CreateInspectorGUI();
                    gui.name = rootName;
                    element.Add(gui);

                    foreach (var propertyField in gui.Query<PropertyField>().ToList())
                    {
                        if (propertyField.bindingPath == data.PropertyPath)
                        {
                            propertyField.RegisterCallback<GeometryChangedEvent>(RegisterChildren);

                            void RegisterChildren(GeometryChangedEvent evt)
                            {
                                propertyField.UnregisterCallback<GeometryChangedEvent>(RegisterChildren);
                                var children = propertyField.Query<PropertyField>().ToList();

                                foreach (var c in children)
                                {
                                    c.RegisterValueChangeCallback(_ => WriteChanges());
                                }

                                if (children.Count == 0)
                                {
                                    propertyField.RegisterValueChangeCallback(_ => WriteChanges());
                                }
                            }

                            void WriteChanges()
                            {
                                var source = clone.FindProperty(data.PropertyPath);

                                var property = instanceProperty.GetArrayElementAtIndex(i).FindPropertyRelative(nameof(Instance.Serialized));
                                SerializedValue.SerializePropertyIntoSerializedValue(property, source);
                                instanceProperty.serializedObject.ApplyModifiedProperties();
                            }
                        }
                        else
                        {
                            propertyField.RemoveFromHierarchy();
                        }
                    }
                },
                overridingAddButtonBehavior = ListViewOverridingAddButtonBehavior,
                onRemove = ListViewOnRemove,
            };

            listView.itemIndexChanged += (src, dst) =>
            {
                instanceProperty.MoveArrayElement(src, dst);
                instanceProperty.serializedObject.ApplyModifiedProperties();
            };

            instanceParent.Add(listView);

            return;

            void ListViewOverridingAddButtonBehavior(BaseListView view, Button button)
            {
                var searchWindow = SearchWindow.Create();

                searchWindow.Title = "Add Instance";
                searchWindow.Items = instanceItems;

                searchWindow.OnSelection += item =>
                {
                    AddOverride(instanceProperty, item, instanceItems, overrides);
                    instanceProperty.serializedObject.ApplyModifiedProperties();
                    view.RefreshItems();
                };

                const int padding = 4;
                const int height = 300;
                var editorWindow = VisualElementUtil.GetEditorWindow(button);
                var screenPosition = editorWindow.position.position + new Vector2(padding, button.worldBound.yMax);
                var size = new Vector2(editorWindow.position.width - (padding * 2), height);
                var r = Screen.currentResolution;
                screenPosition.y = Mathf.Clamp(screenPosition.y, 0, r.height - height);

                var rect = new Rect
                {
                    position = screenPosition,
                    size = size,
                };

                searchWindow.position = rect;
                searchWindow.ShowPopup();
            }

            void ListViewOnRemove(BaseListView view)
            {
                if (view.selectedIndices.Any())
                {
                    // Descending so array removal doesn't break
                    var indices = view.selectedIndices.OrderByDescending(i => i).ToList();
                    foreach (var i in indices)
                    {
                        AddSearchItemBack(i);
                    }

                    instanceProperty.serializedObject.ApplyModifiedProperties();
                    view.viewController.RemoveItems(indices);
                    view.ClearSelection();
                }
                else if (view.itemsSource.Count > 0)
                {
                    var index = view.itemsSource.Count - 1;
                    AddSearchItemBack(index);

                    instanceProperty.serializedObject.ApplyModifiedProperties();
                    view.viewController.RemoveItem(index);
                }

                instanceItems.Sort(new SortByPath());

                return;

                void AddSearchItemBack(int index)
                {
                    instanceProperty.DeleteArrayElementAtIndex(index);

                    var data = overrides[index];
                    instanceItems.Add(new SearchView.Item
                    {
                        Path = data.Path,
                        Data = data,
                    });
                }
            }
        }

        private static void AddOverride(SerializedProperty serializedProperty, SearchView.Item item, List<SearchView.Item> instanceItems, List<ItemInstanceData> overrides)
        {
            instanceItems.Remove(item);

            var data = (ItemInstanceData)item.Data;

            serializedProperty.InsertArrayElementAtIndex(serializedProperty.arraySize);
            var targetProperty = serializedProperty.GetArrayElementAtIndex(serializedProperty.arraySize - 1);

            targetProperty.FindPropertyRelative(nameof(Instance.Node)).objectReferenceValue = data.OriginalNode;

            var serialized = targetProperty.FindPropertyRelative(nameof(Instance.Serialized));

            // Get original value and serialize it
            var soOriginal = new SerializedObject(data.OriginalNode);
            var spOriginal = soOriginal.FindProperty(data.PropertyPath);
            SerializedValue.SerializePropertyIntoSerializedValue(serialized, spOriginal);
            overrides.Add(data);
        }

        private static List<ItemInstanceData> CreateExistingOverrides(SerializedProperty property, List<SearchView.Item> instanceItems)
        {
            var overrides = new List<ItemInstanceData>();
            var changed = false;

            // Add and cleanup existing properties
            for (var i = property.arraySize - 1; i >= 0; i--)
            {
                var p = property.GetArrayElementAtIndex(i);
                var node = p.FindPropertyRelative(nameof(Instance.Node)).objectReferenceValue;

                if (!node)
                {
                    // Node was deleted
                    property.DeleteArrayElementAtIndex(i);
                    changed = true;
                    continue;
                }

                var fieldName = SerializedValue.ReadTargetPath(p.FindPropertyRelative(nameof(Instance.Serialized)));

                var itemIndex = instanceItems.FindIndex(f =>
                {
                    var data = (ItemInstanceData)f.Data;
                    return data.OriginalNode == node && data.PropertyPath == fieldName;
                });

                if (itemIndex == -1)
                {
                    // Field was likely deleted
                    // TODO try to use formally serialized as
                    property.DeleteArrayElementAtIndex(i);
                    changed = true;
                    continue;
                }

                var itemData = (ItemInstanceData)instanceItems[itemIndex].Data;
                instanceItems.RemoveAt(itemIndex); // Remove it so can't add it again

                overrides.Add(itemData);
            }

            // Add any missing always add
            for (var itemIndex = instanceItems.Count - 1; itemIndex >= 0; itemIndex--)
            {
                var itemData = (ItemInstanceData)instanceItems[itemIndex].Data;
                if (!itemData.AlwaysAdd)
                {
                    continue;
                }

                AddOverride(property, instanceItems[itemIndex], instanceItems, overrides);
                changed = true;
            }

            if (changed)
            {
                property.serializedObject.ApplyModifiedProperties();
            }

            // We populated this in reverse so we could remove elements but we want to fix up order.
            overrides.Reverse();
            return overrides;
        }

        private static VisualElement CreateVariant(SerializedProperty child)
        {
            var node = child.FindPropertyRelative(nameof(Variant.Node));
            var variantNode = node.objectReferenceValue as GraphVariantNode;

            var value = child.FindPropertyRelative(nameof(Variant.Value));

            var choices = new List<string>();
            string displayName;
            if (!variantNode)
            {
                displayName = "Nothing";
            }
            else
            {
                displayName = variantNode.Name;

                var assetPath = AssetDatabase.GetAssetPath(variantNode);
                var asset = AssetDatabase.LoadAssetAtPath<TA>(assetPath);
                if (asset)
                {
                    for (var i = 0; i < variantNode.VariantCount; i++)
                    {
                        var n = "Nothing";

                        foreach (var e in asset.Graph.Edges)
                        {
                            if (e.Output == variantNode && e.OutputPort == $"{GraphVariantNodeElement.ActionPrefix}{i}")
                            {
                                // TODO handle output
                                if (e.Input is NamedNode named)
                                {
                                    n = named.Name;
                                }
                                else if (e.Input)
                                {
                                    n = e.Input.name;
                                }

                                break;
                            }
                        }

                        choices.Add(n);
                    }
                }
            }

            var field = new DropdownField(displayName, choices, value.intValue);
            field.AddToClassList(DropdownField.alignedFieldUssClassName);

            field.RegisterValueChangedCallback(_ =>
            {
                value.intValue = field.index;
                value.serializedObject.ApplyModifiedProperties();
            });

            return field;
        }

        private static void CheckForMissingNodes(TA graph, SerializedProperty property)
        {
            var set = new HashSet<GraphVariantNode>();

            GetAllVariantNodes(graph, set);

            var changed = false;

            // Remove invalid fields first
            for (var i = property.arraySize - 1; i >= 0; i--)
            {
                var child = property.GetArrayElementAtIndex(i);

                var node = child.FindPropertyRelative(nameof(Variant.Node)).objectReferenceValue as GraphVariantNode;

                // Asset was deleted or no longer found in graph
                if (!node || !set.Remove(node))
                {
                    // Remove the variant
                    property.DeleteArrayElementAtIndex(i);
                    changed = true;
                }
            }

            // Anything remaining in set needs to be added as its new
            foreach (var node in set)
            {
                property.InsertArrayElementAtIndex(property.arraySize);
                var i = property.GetArrayElementAtIndex(property.arraySize - 1);
                i.Copy().FindPropertyRelative(nameof(Variant.Node)).objectReferenceValue = node;
                i.Copy().FindPropertyRelative(nameof(Variant.Value)).intValue = node.Default;

                changed = true;
            }

            if (changed)
            {
                property.serializedObject.ApplyModifiedProperties();
            }
        }

        private static void GetAllVariantNodes(TA graph, HashSet<GraphVariantNode> set)
        {
            var assetPath = AssetDatabase.GetAssetPath(graph);
            foreach (var subAsset in AssetDatabase.LoadAllAssetRepresentationsAtPath(assetPath))
            {
                if (!subAsset)
                {
                    continue;
                }

                switch (subAsset)
                {
                    case GraphVariantNode variantNode:
                    {
                        set.Add(variantNode);
                        break;
                    }

                    case ILinkedGraphs<TA> linkNode:
                        foreach (var link in linkNode.LinkedGraphs)
                        {
                            if (link)
                            {
                                GetAllVariantNodes(link, set);
                            }
                        }

                        break;
                }
            }
        }

        private static void PopulateItems(TA graph, List<SearchView.Item> items, Uniqueness uniqueness)
        {
            if (!uniqueness.TryGetUniqueGraphName(graph, out var graphName))
            {
                return;
            }

            var assetPath = AssetDatabase.GetAssetPath(graph);
            foreach (var subAsset in AssetDatabase.LoadAllAssetRepresentationsAtPath(assetPath))
            {
                if (!subAsset)
                {
                    continue;
                }

                if (subAsset is not BaseNode baseNode)
                {
                    continue;
                }

                if (subAsset is ILinkedGraphs<TA> linkNode)
                {
                    foreach (var link in linkNode.LinkedGraphs)
                    {
                        if (link)
                        {
                            PopulateItems(link, items, uniqueness);
                        }
                    }
                }

                // Ignore the variant nodes
                if (subAsset is GraphVariantNode)
                {
                    continue;
                }

                var nodeName = uniqueness.GetUniqueNodeName(graphName, baseNode);
                var rootPath = $"{graphName}/{nodeName}";

                var cloneNode = Object.Instantiate(baseNode);
                var clone = new SerializedObject(cloneNode);

                foreach (var sp in SerializedHelper.IterateAllChildren(clone, false))
                {
                    if (!SerializedValue.CanSerialize(sp))
                    {
                        continue;
                    }

                    var fieldType = sp.GetFieldType();

                    if (fieldType == null)
                    {
                        continue;
                    }

                    var field = sp.GetFieldInfo();
                    if (field == null)
                    {
                        continue;
                    }

                    if (field.IsDefined(typeof(HideInstanceAttribute)))
                    {
                        continue;
                    }

                    var alwaysAdd = field.IsDefined(typeof(AlwaysAddInstanceAttribute));

                    var path = $"{rootPath}/{sp.propertyPath}";
                    items.Add(new SearchView.Item
                    {
                        Path = path,
                        Data = new ItemInstanceData(baseNode, cloneNode, sp.propertyPath, path, alwaysAdd),
                    });
                }
            }
        }

        private class Cache
        {
            public SerializedObject? SerializedObject;

            public SerializedProperty? AssetProperty;
            public SerializedProperty? VariantProperty;
            public SerializedProperty? InstanceProperty;

            public Foldout? VariantParent;
            public Foldout? InstanceParent;
            public PropertyField? AssetField;

            public TA? Asset => this.AssetProperty!.objectReferenceValue as TA;
        }

        private class ItemInstanceData
        {
            public readonly BaseNode OriginalNode;
            public readonly BaseNode CloneNode;
            public readonly string PropertyPath;
            public readonly string Path;
            public readonly bool AlwaysAdd;

            public ItemInstanceData(BaseNode originalNode, BaseNode cloneNode, string propertyPath, string path, bool alwaysAdd)
            {
                this.OriginalNode = originalNode;
                this.CloneNode = cloneNode;
                this.PropertyPath = propertyPath;
                this.Path = path;
                this.AlwaysAdd = alwaysAdd;
            }
        }

        private class SortByPath : IComparer<SearchView.Item>
        {
            public int Compare(SearchView.Item x, SearchView.Item y)
            {
                var xx = x.Path.Split('/');
                var yy = y.Path.Split('/');

                return string.Compare(xx[0], yy[0], StringComparison.Ordinal);
            }
        }

        private class Uniqueness
        {
            private readonly Dictionary<TA, string> graphNameMap = new();
            private readonly HashSet<string> graphNames = new();

            private readonly HashSet<UniqueName> nodeNames = new();

            // It's possible to name nodes the same thing so this ensures they get separated
            public bool TryGetUniqueGraphName(TA graph, out string graphName)
            {
                if (this.graphNameMap.TryGetValue(graph, out graphName))
                {
                    // Has already been processed
                    return false;
                }

                graphName = graph.name;

                if (!this.graphNames.Add(graphName))
                {
                    var index = 0;
                    do
                    {
                        graphName = $"{graph.name} ({index++})";
                    }
                    while (!this.graphNames.Add(graphName));
                }

                this.graphNameMap.Add(graph, graphName);

                return true;
            }

            public string GetUniqueNodeName(string graphName, BaseNode node)
            {
                string nodeName;
                if (node is NamedNode namedNode && !string.IsNullOrWhiteSpace(namedNode.Name))
                {
                    nodeName = $"{namedNode.Name} ({node.GetType().Name})";
                }
                else
                {
                    nodeName = $"{node.name} ({node.GetType().Name})";
                }

                var uniqueName = new UniqueName(graphName, nodeName);
                if (!this.nodeNames.Add(uniqueName))
                {
                    var index = 0;
                    do
                    {
                        uniqueName = new UniqueName(graphName, $"{nodeName} ({index++})");
                    }
                    while (!this.nodeNames.Add(uniqueName));
                }

                return uniqueName.NodeName;
            }

            private readonly struct UniqueName : IEquatable<UniqueName>
            {
                public readonly string GraphName;
                public readonly string NodeName;

                public UniqueName(string graphName, string nodeName)
                {
                    this.GraphName = graphName;
                    this.NodeName = nodeName;
                }

                public bool Equals(UniqueName other)
                {
                    return this.GraphName == other.GraphName && this.NodeName == other.NodeName;
                }

                public override int GetHashCode()
                {
                    unchecked
                    {
                        return (this.GraphName.GetHashCode() * 397) ^ this.NodeName.GetHashCode();
                    }
                }
            }
        }

        private static class PrefabRevertManager
        {
            private static readonly Dictionary<SerializedObject, Action<GameObject>> Subscribers = new();
            private static bool isSubscribed;

            public static void Subscribe(SerializedObject serializedObject, Action<GameObject> callback)
            {
                Subscribers[serializedObject] = callback;

                if (!isSubscribed)
                {
                    PrefabUtility.prefabInstanceReverted += OnPrefabReverted;
                    isSubscribed = true;
                }
            }

            private static void OnPrefabReverted(GameObject obj)
            {
                // Clean up dead references and call live ones
                using var pool = ListPool<SerializedObject>.Get(out var deadRefs);

                foreach (var (so, e) in Subscribers)
                {
                    try
                    {
                        if (so.targetObject != null)
                        {
                            e.Invoke(obj);
                        }
                        else
                        {
                            deadRefs.Add(so);
                        }
                    }
                    catch (Exception)
                    {
                        deadRefs.Add(so);
                    }
                }

                foreach (var deadRef in deadRefs)
                {
                    Subscribers.Remove(deadRef);
                }
            }
        }
    }
}