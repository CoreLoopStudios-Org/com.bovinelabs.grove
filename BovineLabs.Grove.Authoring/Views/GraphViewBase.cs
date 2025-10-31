// <copyright file="GraphViewBase.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Authoring.Views
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Reflection;
    using BovineLabs.Core.Collections;
    using BovineLabs.Core.Utility;
    using BovineLabs.Grove.Authoring.Nodes;
    using BovineLabs.Grove.Authoring.Nodes.Graph;
    using BovineLabs.Grove.Core;
    using Unity.Mathematics;
    using UnityEditor;
    using UnityEditor.Experimental.GraphView;
    using UnityEngine;
    using UnityEngine.Pool;
    using UnityEngine.UIElements;
    using Object = UnityEngine.Object;

    [Serializable]
    public class SerializedNodes
    {
        public Vector2 Position;
        public BaseNode[] Nodes;
    }

    public abstract class GraphViewBase : GraphView
    {
        private readonly Type contextType;
        protected static readonly Vector2 DefaultNodeSize = new(150, 200);

        private readonly Dictionary<INodeElement, GraphInspector> inspectors = new();

        private Type[] baseNodes;
        private Dictionary<int, MethodInfo> executionImpl;
        private Dictionary<int, MethodInfo> dataImpl;
        private Dictionary<int, MethodInfo> optionImpl;
        private Vector2 cachedMousePosition;

        protected GraphViewBase(GraphAsset graphAsset, EditorWindow editorWindow, Type contextType)
        {
            this.contextType = contextType;
            this.EditorWindow = editorWindow;
            this.GraphAsset = graphAsset;
            const string stylePath = "Packages/com.bovinelabs.grove/BovineLabs.Grove.Authoring/Style/" + "GraphView.uss";
            this.styleSheets.Add(AssetDatabase.LoadAssetAtPath<StyleSheet>(stylePath));

            this.Listener = new DefaultEdgeConnectorListener(this);

            this.serializeGraphElements = SerializeNodes;
            this.unserializeAndPaste = this.UnserializeAndPasteNodes;

            // canPasteSerializedData;
            // this.deleteSelection = this.DeleteSelection;
            this.SetupZoom(ContentZoomer.DefaultMinScale, ContentZoomer.DefaultMaxScale);
            this.RegisterCallback<MouseMoveEvent>(this.OnMouseMoveEvent);

            this.AddManipulator(new ContentDragger());
            this.AddManipulator(new SelectionDragger());
            this.AddManipulator(new RectangleSelector());

            var grid = new GridBackground();
            this.Insert(0, grid);
            grid.StretchToParentSize();
        }

        public DefaultEdgeConnectorListener Listener { get; }

        public GraphAsset GraphAsset { get; }

        public EditorWindow EditorWindow { get; }

        protected bool DisallowUndo { get; private set; }

        protected Type[] BaseNodes => this.baseNodes ??= ReflectionUtility.GetAllImplementations<BaseNode>().ToArray();

        protected Dictionary<int, MethodInfo> ExecutionImpl => GetImpl<ExecuteNodeAttribute>(ref this.executionImpl, this.contextType);

        protected Dictionary<int, MethodInfo> DataImpl => GetImpl<DataNodeAttribute>(ref this.dataImpl, this.contextType);

        protected Dictionary<int, MethodInfo> OptionImpl => GetImpl<OptionScorerNodeAttribute>(ref this.optionImpl, this.contextType);

        public override List<Port> GetCompatiblePorts(Port startPort, NodeAdapter nodeAdapter)
        {
            var compatiblePorts = new List<Port>();

            this.ports.ForEach(port =>
            {
                // Stop linking to the same port, the same node or to ports that face the same direction
                if (startPort == port || startPort.node == port.node || startPort.direction == port.direction)
                {
                    return;
                }

                if (startPort.portType != port.portType)
                {
                    return;
                }

                // TODO infinite loop checking
                compatiblePorts.Add(port);
            });

            return compatiblePorts;
        }

        public void Select(INodeElement element)
        {
            if (!this.inspectors.TryGetValue(element, out var inspect) || !inspect)
            {
                this.inspectors[element] = inspect = ScriptableObject.CreateInstance<GraphInspector>();
                inspect.Element = element;
                inspect.Data = element.Data;
            }

            Selection.activeObject = inspect;
        }

        public virtual void OnUndo()
        {
            // To ensure nested destroy -> undo objects reappear in the hierarchy
            AssetDatabase.ImportAsset(AssetDatabase.GetAssetPath(this.GraphAsset));

            this.DisallowUndo = true;

            using var pool1 = ListPool<GraphElement>.Get(out var toDelete);
            using var pool2 = ListPool<INodeElement>.Get(out var allNodes);

            allNodes.AddRange(this.nodes.OfType<INodeElement>());

            // Handle recreating nodes first so they can be used
            UndoRedoPositions(allNodes);
            this.UndoRedoNodes(allNodes, toDelete);
            this.UndoRedoLinks(allNodes, toDelete);

            this.DeleteElements(toDelete);

            this.DisallowUndo = false;
        }

        protected IEnumerable<BaseNode> GetAllNodes()
        {
            // TODO remove once we've migrated all data
            if (this.GraphAsset.Graph.Nodes.Count == 0)
            {
                var childAssets = AssetDatabase.LoadAllAssetRepresentationsAtPath(AssetDatabase.GetAssetPath(this.GraphAsset));
                this.GraphAsset.Graph.Nodes.AddRange(childAssets.OfType<BaseNode>());
                EditorUtility.SetDirty(this.GraphAsset);
            }

            return this.GraphAsset.Graph.Nodes.Where(n => n);
        }

        protected void AddNode(INodeElement element, Rect rect)
        {
            element.DefineNode(this);
            var node = (Node)element;
            node.SetPosition(rect);
            this.AddElement(node);
        }

        protected void CreateNode(Type type, Vector2 position, bool undo = true)
        {
            var node = (BaseNode)ScriptableObject.CreateInstance(type);

            var rect = new Rect(position, DefaultNodeSize);
            var element = node.CreateElement(rect);
            this.AddNode(element, rect);

            node.name = NameUtility.GetDefaultName(node);

            if (undo)
            {
                Undo.RegisterCreatedObjectUndo(node, "Create Node");
                Undo.RegisterFullObjectHierarchyUndo(this.GraphAsset, "Add Node To Graph");
            }

            this.GraphAsset.Graph.Nodes.Add(node);

            AssetDatabase.AddObjectToAsset(node, this.GraphAsset);

            EditorUtility.SetDirty(this.GraphAsset);
            AssetDatabase.SaveAssets();
        }

        protected void Instantiate(BaseNode[] nodesToInstantiate, Vector2 offset)
        {
            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Create Node");

            foreach (var n in nodesToInstantiate)
            {
                var node = Object.Instantiate(n);

                var rect = n.Bounds;
                rect.position += offset;
                var element = node.CreateElement(rect);
                this.AddNode(element, rect);

                Undo.RegisterCreatedObjectUndo(node, "Create Node");
                Undo.RegisterFullObjectHierarchyUndo(this.GraphAsset, "Add Node To Graph");

                this.GraphAsset.Graph.Nodes.Add(node);

                AssetDatabase.AddObjectToAsset(node, this.GraphAsset);

                EditorUtility.SetDirty(this.GraphAsset);
            }

            Undo.CollapseUndoOperations(Undo.GetCurrentGroup());

            AssetDatabase.SaveAssets();
        }

        protected Vector2 LocalMousePosition()
        {
            return this.contentViewContainer.WorldToLocal(this.cachedMousePosition);
        }

        private static Dictionary<int, MethodInfo> GetImpl<T>(ref Dictionary<int, MethodInfo> impl, Type contextType)
            where T : Attribute, IAttributeWithType
        {
            if (impl == null)
            {
                impl = new Dictionary<int, MethodInfo>();
                foreach (var (method, attribute) in ReflectionUtility.GetMethodsAndAttribute<T>())
                {
                    if (!ValidateMethod(method, contextType))
                    {
                        continue;
                    }

                    if (!impl.TryAdd(attribute.Type, method))
                    {
                        var existing = impl[attribute.Type];
                        Debug.LogError($"Multiple {nameof(ExecuteNodeAttribute)} attributes with {attribute.Type}. From {method} and {existing}");
                    }
                }
            }

            return impl;
        }

        private static bool ValidateMethod(MethodInfo method, Type contextType)
        {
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

        private static bool ValidateContext(ParameterInfo parameter, Type expectedType)
        {
            var paramType = parameter.ParameterType;

            var contextInterface = paramType.GetInterfaces().FirstOrDefault(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IContext<>));

            if (contextInterface != null)
            {
                // Extract the generic argument
                var genericArgument = contextInterface.GetGenericArguments()[0];
                return genericArgument == expectedType;
            }

            // If no context interface, it's fine
            return true;
        }

        private static string SerializeNodes(IEnumerable<GraphElement> elements)
        {
            var graphViews = elements
                .Where(e => e is not GraphInputNodeElement) // Don't allow input node to copy
                .OfType<INodeElement>()
                .Select(s => s.Data)
                .ToArray();

            if (graphViews.Length == 0)
            {
                return null;
            }

            var serialize = new SerializedNodes
            {
                Position = graphViews.First().Bounds.position,
                Nodes = graphViews,
            };

            return JsonUtility.ToJson(serialize);
        }

        private static void UndoRedoPositions(List<INodeElement> allNodes)
        {
            foreach (var node in allNodes)
            {
                if (!node.Data)
                {
                    continue;
                }

                var pos = node.GetPosition();

                // If window is in the background, it won't be positioned yet
                if (math.any(math.isnan(pos.size)))
                {
                    continue;
                }

                var bounds = node.Data.Bounds;

                if (!mathex.Approximately(bounds.position, pos.position, Mathf.Epsilon * 8f))
                {
                    node.SetPosition(node.Data.Bounds);
                }
            }
        }

        private void UndoRedoNodes(List<INodeElement> allNodes, List<GraphElement> toDelete)
        {
            using var listPool = ListPool<BaseNode>.Get(out var toCreate);
            var children = this.GetAllNodes().ToArray();

            foreach (var baseNode in allNodes)
            {
                if (children.Any(c => baseNode.Data == c))
                {
                    continue;
                }

                toDelete.Add((GraphElement)baseNode);
            }

            foreach (var asset in children)
            {
                if (allNodes.Any(n => n.Data == asset))
                {
                    continue;
                }

                toCreate.Add(asset);
            }

            foreach (var n in toCreate)
            {
                var element = n.CreateElement(n.Bounds);
                this.AddNode(element, n.Bounds);
                allNodes.Add(element);
            }
        }

        private void UndoRedoLinks(List<INodeElement> allNodes, List<GraphElement> toDelete)
        {
            using var pool1 = ListPool<EdgeSerializedData>.Get(out var edgeData);
            using var pool2 = ListPool<(GraphPort, GraphPort)>.Get(out var toConnect);

            // Undo links
            foreach (var edge in this.graphElements.OfType<Edge>())
            {
                var sd = new EdgeSerializedData(edge);
                if (!this.GraphAsset.Graph.Edges.Contains(sd))
                {
                    toDelete.Add(edge);
                }
                else
                {
                    edgeData.Add(sd);
                }
            }

            // Redo links
            foreach (var e in this.GraphAsset.Graph.Edges)
            {
                if (edgeData.Contains(e))
                {
                    continue;
                }

                var input = allNodes.FirstOrDefault(n => n.Data == e.Input);
                var output = allNodes.FirstOrDefault(n => n.Data == e.Output);
                if (e.Input == null || e.Output == null || input == null || output == null)
                {
                    Debug.LogWarning($"Could not recreate edge between {e.Input} and {e.Output}");
                }
                else
                {
                    var inputPort = input.InputPorts().FirstOrDefault(p => p.ID == e.InputPort);
                    if (inputPort == null)
                    {
                        Debug.LogWarning($"Input port {e.InputPort} on {e.Input} no longer found");
                        continue;
                    }

                    var outputPort = output.OutputPorts().FirstOrDefault(p => p.ID == e.OutputPort);
                    if (outputPort == null)
                    {
                        Debug.LogWarning($"Output port {e.OutputPort} on {e.Output} no longer found");
                        continue;
                    }

                    toConnect.Add((inputPort, outputPort));
                }
            }

            foreach (var (inputPort, outputPort) in toConnect)
            {
                this.Add(inputPort.ConnectTo(outputPort));
            }
        }

        private void UnserializeAndPasteNodes(string operationName, string data)
        {
            var json = JsonUtility.FromJson<SerializedNodes>(data);

            if (json.Nodes == null)
            {
                return;
            }

            var basePosition = json.Position;
            var position = this.LocalMousePosition();

            var offset = position - basePosition;
            this.Instantiate(json.Nodes, offset);
        }

        private void OnMouseMoveEvent(MouseMoveEvent evt)
        {
            this.cachedMousePosition = evt.mousePosition;
        }
    }
}