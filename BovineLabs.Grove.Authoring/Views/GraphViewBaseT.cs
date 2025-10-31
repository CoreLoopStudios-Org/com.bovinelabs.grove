// <copyright file="GraphViewBaseT.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Authoring.Views
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Reflection;
    using BovineLabs.Core.Editor.SearchWindow;
    using BovineLabs.Core.Extensions;
    using BovineLabs.Core.Utility;
    using BovineLabs.Grove.Authoring.Nodes;
    using BovineLabs.Grove.Authoring.Nodes.Graph;
    using UnityEditor;
    using UnityEditor.Experimental.GraphView;
    using UnityEngine;
    using UnityEngine.UIElements;
    using Object = UnityEngine.Object;
    using SearchWindow = BovineLabs.Core.Editor.SearchWindow.SearchWindow;

    public class GraphViewBase<TAsset> : GraphViewBase
        where TAsset : GraphAsset
    {
        private readonly List<SearchView.Item> items = new();

        private readonly TAsset asset;

        /// <summary> Initializes a new instance of the <see cref="GraphViewBase{TAsset}"/> class for the editor window. </summary>
        /// <param name="editorWindow"> The editor window. </param>
        /// <param name="asset"> The asset. </param>
        /// <param name="contextType"> The IContext type. </param>
        /// <param name="validNodes"> Valid node matcher. Not necessarily individual nodes, usually an interface. </param>
        public GraphViewBase(EditorWindow editorWindow, TAsset asset, Type contextType, Type[] validNodes)
            : base(asset, editorWindow, contextType)
        {
            this.asset = asset;
            this.SetupNodes(contextType, validNodes);
            this.nodeCreationRequest = this.NodeCreationRequest;

            this.graphViewChanged = this.OnGraphViewChanged;
            this.LoadOrCreate();
        }

        /// <summary>Initializes a new instance of the <see cref="GraphViewBase{TAsset}"/> class for baking. </summary>
        /// <param name="asset"> The asset. </param>
        internal GraphViewBase(TAsset asset)
            : base(asset, null, null)
        {
            this.asset = asset;
            this.LoadOrCreate();
        }

        private void LoadOrCreate()
        {
            if (!this.TryLoad())
            {
                if (this.asset.RequireInput)
                {
                    // New graph
                    this.CreateNode(typeof(GraphInputNode), new Vector2(100, 100), false);
                }
            }
        }

        private bool TryLoad()
        {
            // Create all the saved nodes
            var created = new Dictionary<BaseNode, INodeElement>();

            var allNodes = this.GetAllNodes().ToArray();

            if (allNodes.Length == 0)
            {
                return false;
            }

            foreach (var n in allNodes)
            {
                var element = n.CreateElement(n.Bounds);
                this.AddNode(element, n.Bounds);
                created.Add(n, element);
            }

            // Clean old edges, we'll add them back
            var edgeCopy = this.asset.Graph.Edges.ToArray();
            this.asset.Graph.Edges.Clear();

            // Reconnect everything
            foreach (var e in edgeCopy)
            {
                if (e.Input == null || e.Output == null || !created.TryGetValue(e.Input, out var input) || !created.TryGetValue(e.Output, out var output))
                {
                    continue;
                }

                var inputPort = input.InputPorts().FirstOrDefault(p => p.ID == e.InputPort);
                if (inputPort == null)
                {
                    Debug.Log($"Input port {e.InputPort} on {e.Input} no longer found");
                    continue;
                }

                var outputPort = output.OutputPorts().FirstOrDefault(p => p.ID == e.OutputPort);
                if (outputPort == null)
                {
                    Debug.Log($"Output port {e.OutputPort} on {e.Output} no longer found");
                    continue;
                }

                this.Add(inputPort.ConnectTo(outputPort));
                this.asset.Graph.Edges.Add(e);
            }

            EditorUtility.SetDirty(this.asset);

            return true;
        }

        private GraphViewChange OnGraphViewChanged(GraphViewChange changes)
        {
            if (changes.edgesToCreate?.Count == 0 && changes.elementsToRemove?.Count == 0 && changes.movedElements?.Count == 0)
            {
                return changes;
            }

            if (changes.edgesToCreate != null)
            {
                if (!this.DisallowUndo)
                {
                    Undo.RecordObject(this.asset, "Create Edge");
                }

                foreach (var edge in changes.edgesToCreate)
                {
                    this.asset.Graph.Edges.Add(new EdgeSerializedData
                    {
                        InputPort = ((GraphPort)edge.input).ID,
                        Input = ((INodeElement)edge.input.node).Data,
                        OutputPort = ((GraphPort)edge.output).ID,
                        Output = ((INodeElement)edge.output.node).Data,
                    });
                }

                EditorUtility.SetDirty(this.asset);
                AssetDatabase.SaveAssets();
            }

            if (changes.elementsToRemove != null)
            {
                // Disallow deleting the input node
                for (var index = changes.elementsToRemove.Count - 1; index >= 0; index--)
                {
                    var c = changes.elementsToRemove[index];
                    if (this.asset.RequireInput && c is GraphInputNodeElement)
                    {
                        changes.elementsToRemove.RemoveAt(index);
                    }
                }

                if (changes.elementsToRemove.Count > 0)
                {
                    foreach (var e in changes.elementsToRemove)
                    {
                        if (!this.DisallowUndo)
                        {
                            Undo.RegisterFullObjectHierarchyUndo(this.asset, "Delete Elements");
                        }

                        switch (e)
                        {
                            case INodeElement node:
                                this.GraphAsset.Graph.Nodes.Remove(node.Data);
                                if (node.Data)
                                {
                                    if (!this.DisallowUndo)
                                    {
                                        Undo.DestroyObjectImmediate(node.Data);
                                    }
                                    else
                                    {
                                        Object.DestroyImmediate(node.Data);
                                    }
                                }

                                break;

                            case Edge edge:
                            {
                                var sd = new EdgeSerializedData(edge);
                                this.asset.Graph.Edges.Remove(sd);

                                break;
                            }
                        }
                    }

                    EditorUtility.SetDirty(this.asset);
                    AssetDatabase.SaveAssets();
                }
            }

            if (changes.movedElements != null)
            {
                INodeElement[] baseNodes = changes.movedElements.OfType<INodeElement>().ToArray();

                if (!this.DisallowUndo)
                {
                    Undo.RecordObjects(baseNodes.Select(n => (Object)n.Data).ToArray(), "Move Elements");
                }

                foreach (var node in baseNodes)
                {
                    node.Data.Bounds = ((Node)node).localBound;
                    EditorUtility.SetDirty(node.Data);
                }
            }

            return changes;
        }

        private void SetupNodes(Type contextType, Type[] validNodes)
        {
            // Force required
            if (!validNodes.Contains(typeof(IRequiredNode)))
            {
                validNodes = validNodes.Append(typeof(IRequiredNode)).ToArray();
            }

            foreach (var node in this.BaseNodes)
            {
                if (typeof(GraphInputNode) == node)
                {
                    continue;
                }

                var nodeAttribute = BaseNode.GetNodeAttribute(node);

                if (!validNodes.Any(n => nodeAttribute.Filter.IsAssignableFrom(n)))
                {
                    continue;
                }

                if (!ValidateLinkAsset(node))
                {
                    continue;
                }

                if (typeof(ExecutionNode).IsAssignableFrom(node))
                {
                    if (!ValidateNode(nodeAttribute.NodeType, contextType, this.ExecutionImpl, typeof(void)))
                    {
                        continue;
                    }
                }
                else if (TypeUtility.GetOpenGenericArgumentType(node, typeof(DataNode<>), out var dataType))
                {
                    if (!ValidateNode(nodeAttribute.NodeType, contextType, this.DataImpl, dataType))
                    {
                        continue;
                    }
                }
                else if (typeof(OptionScorerNode).IsAssignableFrom(node))
                {
                    if (!ValidateNode(nodeAttribute.NodeType, contextType, this.OptionImpl, typeof(float)))
                    {
                        continue;
                    }
                }

                var path = GetPath(node);

                this.items.Add(new SearchView.Item
                {
                    Path = path,
                    Data = node,
                });
            }

            this.items.Sort((item, item1) => string.Compare(item.Path, item1.Path, StringComparison.Ordinal));
        }

        private static string GetPath(Type node)
        {
            var path = node.GetCustomAttribute<NodePathAttribute>()?.NodePath;

            if (string.IsNullOrWhiteSpace(path))
            {
                var split = node.Name.ToSentence().Split(' ');
                path = $"{split[0]}/{string.Join(' ', split.Skip(1).SkipLast(1))}".TrimEnd();
            }

            if (path.EndsWith("/"))
            {
                path = path[..^1];
            }

            return path;
        }

        private static bool ValidateLinkAsset(Type typeToCheck)
        {
            // Get all interfaces that the type implements
            foreach (var interfaceType in typeToCheck.GetInterfaces())
            {
                // Check if this is a generic interface
                if (!interfaceType.IsGenericType || interfaceType.GetGenericTypeDefinition() != typeof(ILinkedGraphs<>))
                {
                    continue;
                }

                var genericArgs = interfaceType.GetGenericArguments();
                return genericArgs[0] == typeof(TAsset);
            }

            // Doesn't have the interface
            return true;
        }

        private static bool ValidateNode(int nodeType, Type contextType, Dictionary<int, MethodInfo> impls, Type returnType)
        {
            // We allow 0 type as it's a pass through
            if (nodeType == 0)
            {
                return true;
            }

            if (!impls.TryGetValue(nodeType, out var method))
            {
                Debug.LogError($"Node {nodeType} implemented without a method");
                return false;
            }

            if (method.ReturnType != returnType)
            {
                Debug.LogError($"Node {nodeType} return type doesn't match node {returnType}");
                return false;
            }

            if (method.ContainsGenericParameters)
            {
                var genericArguments = method.GetGenericArguments();
                if (genericArguments.Length != 1)
                {
                    return false;
                }

                var type = genericArguments[0];

                foreach (var typeConstraint in type.GetGenericParameterConstraints())
                {
                    Type typeImpl;

                    if (!typeConstraint.IsGenericType)
                    {
                        typeImpl = typeConstraint;
                    }
                    else
                    {
                        var g = typeConstraint.GetGenericArguments();
                        if (g.Length != 1)
                        {
                            return false;
                        }

                        g[0] = contextType;
                        try
                        {
                            typeImpl = typeConstraint.GetGenericTypeDefinition().MakeGenericType(g);
                        }
                        catch (Exception)
                        {
                            return false;
                        }
                    }

                    if (typeImpl.IsAssignableFrom(contextType))
                    {
                        continue;
                    }

                    Debug.Log($"Not assignable a {typeConstraint} {contextType}");
                    return false;
                }

                type = type.MakeByRefType();

                foreach (var p in method.GetParameters())
                {
                    if (type == p.ParameterType)
                    {
                        return true;
                    }
                }
            }
            else
            {
                contextType = contextType.MakeByRefType();

                foreach (var p in method.GetParameters())
                {
                    if (p.ParameterType == contextType)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private void NodeCreationRequest(NodeCreationContext obj)
        {
            var searchWindow = SearchWindow.Create();

            var worldMousePosition = this.EditorWindow.rootVisualElement.ChangeCoordinatesTo(this.EditorWindow.rootVisualElement.parent,
                obj.screenMousePosition - this.EditorWindow.position.position);

            var newNodePosition = this.contentViewContainer.WorldToLocal(worldMousePosition);

            searchWindow.Title = "Create Node";
            searchWindow.Items = this.items;
            searchWindow.OnSelection += item =>
            {
                var data = (Type)item.Data;
                this.CreateNode(data, newNodePosition);
            };

            var size = new Rect
            {
                position = obj.screenMousePosition,
                size = new Vector2(350, 400),
            };

            searchWindow.position = size;
            searchWindow.ShowPopup();
        }
    }
}
