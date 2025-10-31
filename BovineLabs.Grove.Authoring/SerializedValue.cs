// <copyright file="SerializedValue.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Authoring
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics.CodeAnalysis;
    using System.Globalization;
    using System.Linq;
    using System.Text;
    using System.Threading;
    using UnityEditor;
    using UnityEngine;

    /// <summary>
    /// Provides Unity-compatible serialization of SerializedProperty values using a flat structure to avoid depth limits.
    /// This class can serialize any SerializedProperty (including nested structs, arrays, and Unity.Object references)
    /// into a flat list structure that Unity can serialize without hitting the 10-level depth limit.
    /// </summary>
    [Serializable]
    public class SerializedValue : IEquatable<SerializedValue>, IComparable<SerializedValue>
    {
        private const int NotAnArray = -1;
        private const char ComponentSeparator = ',';
        private const char KeyframeSeparator = '|';
        private const char KeyframeComponentSeparator = ';';

        // Thread-local caches to reduce allocations
        private static readonly ThreadLocal<Dictionary<string, SerializedProperty>> ChildPropertyCache =
            new(() => new Dictionary<string, SerializedProperty>());

        private static readonly ThreadLocal<StringBuilder> StringBuilderCache = new(() => new StringBuilder(256));

        [SerializeField]
        private List<Node> nodes = new();

        public string TargetPropertyPath => this.nodes.Count > 0 ? this.nodes[0].PropertyPath : string.Empty;

        public IReadOnlyList<Node> Nodes => this.nodes;

        /// <summary>
        /// Validates whether a SerializedProperty can be serialized by this SerializedValue system.
        /// </summary>
        /// <param name="property">The SerializedProperty to validate.</param>
        /// <returns>True if the property can be serialized, false otherwise.</returns>
        public static bool CanSerialize(SerializedProperty property)
        {
            if (property == null)
            {
                return false;
            }

            return CanSerialize(property.propertyType);
        }

        /// <summary>
        /// Validates whether a specific SerializedPropertyType is supported for serialization.
        /// </summary>
        /// <param name="propertyType">The SerializedPropertyType to validate.</param>
        /// <returns>True if the property type can be serialized, false otherwise.</returns>
        public static bool CanSerialize(SerializedPropertyType propertyType)
        {
            switch (propertyType)
            {
                case SerializedPropertyType.Integer:
                case SerializedPropertyType.Boolean:
                case SerializedPropertyType.Float:
                case SerializedPropertyType.String:
                case SerializedPropertyType.Color:
                case SerializedPropertyType.ObjectReference:
                case SerializedPropertyType.ExposedReference:
                case SerializedPropertyType.Vector2:
                case SerializedPropertyType.Vector3:
                case SerializedPropertyType.Vector4:
                case SerializedPropertyType.Rect:
                case SerializedPropertyType.AnimationCurve:
                case SerializedPropertyType.Bounds:
                case SerializedPropertyType.Quaternion:
                case SerializedPropertyType.Vector2Int:
                case SerializedPropertyType.Vector3Int:
                case SerializedPropertyType.RectInt:
                case SerializedPropertyType.BoundsInt:
                case SerializedPropertyType.Enum:
                case SerializedPropertyType.LayerMask:
                case SerializedPropertyType.Character:
                case SerializedPropertyType.Gradient:
                case SerializedPropertyType.Hash128:
                case SerializedPropertyType.RenderingLayerMask:
                case SerializedPropertyType.Generic:
                    return true;

                // Unsupported types
                case SerializedPropertyType.FixedBufferSize:
                case SerializedPropertyType.ManagedReference:
                case SerializedPropertyType.ArraySize:
                default:
                    return false;
            }
        }

        /// <summary>
        /// Reads the target property path from a SerializedProperty that references a SerializedValue field.
        /// </summary>
        /// <param name="property">The SerializedProperty pointing to a SerializedValue field.</param>
        /// <returns>The original property path that was serialized, or empty string if no data exists.</returns>
        public static string ReadTargetPath(SerializedProperty property)
        {
            var p = property.FindPropertyRelative(nameof(nodes));
            return p.arraySize == 0 ? string.Empty : p.GetArrayElementAtIndex(0).FindPropertyRelative(nameof(Node.PropertyPath)).stringValue;
        }

        /// <summary>
        /// Serializes a SerializedProperty into a SerializedValue structure.
        /// </summary>
        /// <param name="property">The property to serialize.</param>
        /// <returns>A new SerializedValue containing the serialized data, or null if the property is null.</returns>
        public static SerializedValue Serialize(SerializedProperty property)
        {
            if (property == null)
            {
                return null;
            }

            var serializedValue = new SerializedValue();
            var nodeIndex = 0;
            SerializeNode(property, serializedValue.nodes, ref nodeIndex);

            return serializedValue;
        }

        /// <summary> Deserializes a SerializedValue back into a SerializedProperty. </summary>
        /// <remarks> Remember to call ApplyModifiedProperties on the SerializedObject. </remarks>
        /// <param name="target">The target SerializedObject to write the deserialized data to.</param>
        /// <param name="source">The serialized data to read from.</param>
        public static void Deserialize(SerializedObject target, SerializedValue source)
        {
            if (target == null || source == null || source.nodes.Count == 0)
            {
                return;
            }

            Deserialize(target.FindProperty(source.TargetPropertyPath), source);
        }

        /// <summary> Deserializes a SerializedValue back into a SerializedProperty. </summary>
        /// <remarks> Remember to call ApplyModifiedProperties on the SerializedObject. </remarks>
        /// <param name="property">The target SerializedProperty to write the deserialized data to.</param>
        /// <param name="source">The serialized data to read from.</param>
        public static void Deserialize(SerializedProperty property, SerializedValue source)
        {
            if (property == null || source == null || source.nodes.Count == 0)
            {
                return;
            }

            // Start deserialization from root node which is always at index 0
            DeserializeNode(property, source.nodes[0], source.nodes);
        }

        /// <summary>
        /// Serializes a SerializedProperty and writes it to another SerializedProperty that references a SerializedValue field.
        /// This is useful when you have a SerializedProperty pointing to a SerializedValue field and want to populate it.
        /// </summary>
        /// <remarks> Remember to call ApplyModifiedProperties on the SerializedObject. </remarks>
        /// <param name="targetSerializedValue">The SerializedProperty pointing to a SerializedValue field.</param>
        /// <param name="sourceProperty">The SerializedProperty containing the data to serialize.</param>
        public static void SerializePropertyIntoSerializedValue(SerializedProperty targetSerializedValue, SerializedProperty sourceProperty)
        {
            var serialized = Serialize(sourceProperty);
            WriteToSerializedValueProperty(targetSerializedValue, serialized);
        }

        /// <summary> Writes a SerializedValue instance to a SerializedProperty that references a SerializedValue field. </summary>
        /// <remarks> Remember to call ApplyModifiedProperties on the SerializedObject. </remarks>
        /// <param name="targetProperty">The SerializedProperty pointing to a SerializedValue field.</param>
        /// <param name="source">The SerializedValue instance to write.</param>
        public static void WriteToSerializedValueProperty(SerializedProperty targetProperty, SerializedValue source)
        {
            var nodesProperty = targetProperty.FindPropertyRelative(nameof(nodes));
            nodesProperty.ClearArray();

            if (source is not { nodes: not null })
            {
                return;
            }

            nodesProperty.arraySize = source.nodes.Count;

            for (var i = 0; i < source.nodes.Count; i++)
            {
                var nodeProperty = nodesProperty.GetArrayElementAtIndex(i);
                var sourceNode = source.nodes[i];

                var childIndicesProperty = nodeProperty.FindPropertyRelative(nameof(Node.ChildIndices));
                childIndicesProperty.arraySize = sourceNode.ChildIndices.Count;
                for (var j = 0; j < sourceNode.ChildIndices.Count; j++)
                {
                    childIndicesProperty.GetArrayElementAtIndex(j).intValue = sourceNode.ChildIndices[j];
                }

                nodeProperty.FindPropertyRelative(nameof(Node.PropertyPath)).stringValue = sourceNode.PropertyPath ?? string.Empty;
                nodeProperty.FindPropertyRelative(nameof(Node.PropertyType)).intValue = sourceNode.PropertyType;
                nodeProperty.FindPropertyRelative(nameof(Node.DebugType)).stringValue = sourceNode.DebugType ?? string.Empty;
                nodeProperty.FindPropertyRelative(nameof(Node.Value)).stringValue = sourceNode.Value ?? string.Empty;
                nodeProperty.FindPropertyRelative(nameof(Node.ArraySize)).intValue = sourceNode.ArraySize;
            }
        }

        /// <summary>
        /// Reads a SerializedProperty that references a SerializedValue field and deserializes it to another SerializedProperty.
        /// This effectively copies the stored data from a SerializedValue field to a target property.
        /// </summary>
        /// <remarks> Remember to call ApplyModifiedProperties on the SerializedObject. </remarks>
        /// <param name="sourceSerializedValue">The SerializedProperty pointing to a SerializedValue field to read from.</param>
        /// <param name="target">The SerializedObject to write the deserialized data to.</param>
        public static void DeserializeFromSerializedValueProperty(SerializedProperty sourceSerializedValue, SerializedObject target)
        {
            var value = new SerializedValue();
            ReadFromSerializedValueProperty(sourceSerializedValue, value);
            Deserialize(target, value);
        }

        /// <summary> Reads a SerializedProperty that references a SerializedValue field and populates a SerializedValue instance. </summary>
        /// <remarks> Remember to call ApplyModifiedProperties on the SerializedObject. </remarks>
        /// <param name="sourceProperty">The SerializedProperty pointing to a SerializedValue field to read from.</param>
        /// <param name="target">The SerializedValue instance to populate with the read data.</param>
        public static void ReadFromSerializedValueProperty(SerializedProperty sourceProperty, SerializedValue target)
        {
            target.nodes.Clear();

            var nodesProperty = sourceProperty.FindPropertyRelative(nameof(nodes));

            if (nodesProperty != null)
            {
                for (var i = 0; i < nodesProperty.arraySize; i++)
                {
                    var nodeProperty = nodesProperty.GetArrayElementAtIndex(i);

                    var childIndicesProperty = nodeProperty.FindPropertyRelative(nameof(Node.ChildIndices));
                    var childIndices = new List<int>(childIndicesProperty.arraySize);
                    for (var j = 0; j < childIndicesProperty.arraySize; j++)
                    {
                        childIndices.Add(childIndicesProperty.GetArrayElementAtIndex(j).intValue);
                    }

                    var node = new Node
                    {
                        ChildIndices = childIndices,
                        PropertyPath = nodeProperty.FindPropertyRelative(nameof(Node.PropertyPath)).stringValue,
                        PropertyType = nodeProperty.FindPropertyRelative(nameof(Node.PropertyType)).intValue,
                        DebugType = nodeProperty.FindPropertyRelative(nameof(Node.DebugType)).stringValue,
                        Value = nodeProperty.FindPropertyRelative(nameof(Node.Value)).stringValue,
                        ArraySize = nodeProperty.FindPropertyRelative(nameof(Node.ArraySize)).intValue,
                    };

                    target.nodes.Add(node);
                }
            }
        }

        /// <summary>
        /// Validates the integrity of the serialized data structure.
        /// Checks for circular references, invalid indices, and structural consistency.
        /// </summary>
        /// <param name="errors">List of validation errors found.</param>
        /// <returns>True if validation passes, false if errors are found.</returns>
        public bool ValidateIntegrity(out List<string> errors)
        {
            errors = new List<string>();

            if (this.nodes == null)
            {
                errors.Add("Nodes list is null");
                return false;
            }

            if (this.nodes.Count == 0)
            {
                return true; // Empty serialized value is valid
            }

            // Check for basic structural issues
            for (var i = 0; i < this.nodes.Count; i++)
            {
                var node = this.nodes[i];
                if (node == null)
                {
                    errors.Add($"Node at index {i} is null");
                    continue;
                }

                // Validate child indices are within bounds
                if (node.ChildIndices != null)
                {
                    foreach (var childIndex in node.ChildIndices)
                    {
                        if (childIndex < 0 || childIndex >= this.nodes.Count)
                        {
                            errors.Add($"Node {i} has invalid child index {childIndex} (valid range: 0-{this.nodes.Count - 1})");
                        }
                    }
                }

                // Validate array size consistency
                if (node.ArraySize != NotAnArray)
                {
                    if (node.ArraySize < 0)
                    {
                        errors.Add($"Node {i} has negative array size: {node.ArraySize}");
                    }
                    else if (node.ChildIndices == null)
                    {
                        errors.Add($"Node {i} has array size {node.ArraySize} but null ChildIndices");
                    }
                    else if (node.ArraySize != node.ChildIndices.Count)
                    {
                        errors.Add($"Node {i} array size mismatch: ArraySize={node.ArraySize}, ChildIndices.Count={node.ChildIndices.Count}");
                    }
                }

                // Basic property path validation
                if (string.IsNullOrEmpty(node.PropertyPath))
                {
                    errors.Add($"Node {i} has null or empty PropertyPath");
                }
            }

            // Check for circular references using depth-first search
            var visited = new HashSet<int>();
            var recursionStack = new HashSet<int>();

            for (var i = 0; i < this.nodes.Count; i++)
            {
                if (!visited.Contains(i))
                {
                    if (this.HasCircularReference(i, visited, recursionStack, errors))
                    {
                        // Error already added in the method
                    }
                }
            }

            return errors.Count == 0;
        }

        /// <inheritdoc/>
        public bool Equals(SerializedValue other)
        {
            if (other is null)
            {
                return false;
            }

            if (ReferenceEquals(this, other))
            {
                return true;
            }

            if (this.nodes.Count != other.nodes.Count)
            {
                return false;
            }

            for (var i = 0; i < this.nodes.Count; i++)
            {
                if (!this.nodes[i].Equals(other.nodes[i]))
                {
                    return false;
                }
            }

            return true;
        }

        /// <inheritdoc/>
        public override bool Equals(object obj)
        {
            return this.Equals(obj as SerializedValue);
        }

        /// <inheritdoc/>
        [SuppressMessage("ReSharper", "NonReadonlyMemberInGetHashCode", Justification = "Unity serialization dictates it's not readonly")]
        public override int GetHashCode()
        {
            unchecked
            {
                var hash = 17;
                foreach (var node in this.nodes)
                {
                    hash = (hash * 31) + (node?.GetHashCode() ?? 0);
                }

                return hash;
            }
        }

        /// <inheritdoc/>
        public int CompareTo(SerializedValue other)
        {
            if (other is null)
            {
                return 1;
            }

            // First compare by node count
            var countComparison = this.nodes.Count.CompareTo(other.nodes.Count);
            if (countComparison != 0)
            {
                return countComparison;
            }

            // Then compare nodes in order
            for (var i = 0; i < this.nodes.Count; i++)
            {
                var nodeComparison = this.nodes[i].CompareTo(other.nodes[i]);
                if (nodeComparison != 0)
                {
                    return nodeComparison;
                }
            }

            return 0;
        }

        /// <summary>
        /// Recursively checks for circular references starting from the given node index.
        /// </summary>
        /// <param name="nodeIndex">Current node index to check.</param>
        /// <param name="visited">Set of all visited nodes.</param>
        /// <param name="recursionStack">Set of nodes in current recursion path.</param>
        /// <param name="errors">List to add errors to.</param>
        /// <returns>True if circular reference found.</returns>
        private bool HasCircularReference(int nodeIndex, HashSet<int> visited, HashSet<int> recursionStack, List<string> errors)
        {
            if (nodeIndex < 0 || nodeIndex >= this.nodes.Count)
            {
                return false; // Invalid index, but not a circular reference
            }

            visited.Add(nodeIndex);
            recursionStack.Add(nodeIndex);

            var node = this.nodes[nodeIndex];
            if (node?.ChildIndices != null)
            {
                foreach (var childIndex in node.ChildIndices)
                {
                    if (childIndex < 0 || childIndex >= this.nodes.Count)
                    {
                        continue; // Skip invalid indices (already reported in main validation)
                    }

                    if (!visited.Contains(childIndex))
                    {
                        if (this.HasCircularReference(childIndex, visited, recursionStack, errors))
                        {
                            return true;
                        }
                    }
                    else if (recursionStack.Contains(childIndex))
                    {
                        errors.Add($"Circular reference detected: Node {nodeIndex} -> Node {childIndex}");
                        return true;
                    }
                }
            }

            recursionStack.Remove(nodeIndex);
            return false;
        }

        /// <summary>
        /// Recursively serializes a SerializedProperty and its children into the flat node list.
        /// </summary>
        /// <param name="property">The property to serialize.</param>
        /// <param name="nodesList">The list to add nodes to.</param>
        /// <param name="nextIndex">The next available index for new nodes.</param>
        /// <returns>The index of the serialized node in the list.</returns>
        private static int SerializeNode(SerializedProperty property, List<Node> nodesList, ref int nextIndex)
        {
            var currentIndex = nextIndex++;

            var node = new Node
            {
                PropertyPath = property.propertyPath,
                PropertyType = (int)property.propertyType,
                ArraySize = NotAnArray,
            };

            // Add node to list first (important for recursive references)
            nodesList.Add(node);

            if (property.isArray && property.propertyType != SerializedPropertyType.String)
            {
                node.ArraySize = property.arraySize;

                for (var i = 0; i < property.arraySize; i++)
                {
                    var element = property.GetArrayElementAtIndex(i);
                    var childIndex = SerializeNode(element, nodesList, ref nextIndex);
                    node.ChildIndices.Add(childIndex);
                }
            }
            else
            {
                switch (property.propertyType)
                {
                    case SerializedPropertyType.Integer:
                    {
                        node.Value = property.intValue.ToString();
                        node.DebugType = typeof(int).FullName;
                        break;
                    }

                    case SerializedPropertyType.Boolean:
                    {
                        node.Value = property.boolValue.ToString();
                        node.DebugType = typeof(bool).FullName;
                        break;
                    }

                    case SerializedPropertyType.Float:
                    {
                        node.Value = property.floatValue.ToString(CultureInfo.InvariantCulture);
                        node.DebugType = typeof(float).FullName;
                        break;
                    }

                    case SerializedPropertyType.String:
                    {
                        node.Value = property.stringValue;
                        node.DebugType = typeof(string).FullName;
                        break;
                    }

                    case SerializedPropertyType.Color:
                    {
                        var color = property.colorValue;
                        node.Value = FormatColor(color);
                        node.DebugType = typeof(Color).FullName;
                        break;
                    }

                    case SerializedPropertyType.ObjectReference:
                    case SerializedPropertyType.ExposedReference:
                    {
                        if (property.objectReferenceValue != null)
                        {
                            var unityObj = property.objectReferenceValue;
                            node.DebugType = unityObj.GetType().FullName;

                            // Use GlobalObjectId for persistent object references across sessions
                            var globalId = GlobalObjectId.GetGlobalObjectIdSlow(unityObj);
                            node.Value = globalId.ToString();
                        }

                        break;
                    }

                    case SerializedPropertyType.Vector2:
                    {
                        var v2 = property.vector2Value;
                        node.Value = FormatVector2(v2);
                        node.DebugType = typeof(Vector2).FullName;
                        break;
                    }

                    case SerializedPropertyType.Vector3:
                    {
                        var v3 = property.vector3Value;
                        node.Value = FormatVector3(v3);
                        node.DebugType = typeof(Vector3).FullName;
                        break;
                    }

                    case SerializedPropertyType.Vector4:
                    {
                        var v4 = property.vector4Value;
                        node.Value = FormatVector4(v4);
                        node.DebugType = typeof(Vector4).FullName;
                        break;
                    }

                    case SerializedPropertyType.Rect:
                    {
                        var rect = property.rectValue;
                        node.Value = FormatRect(rect);
                        node.DebugType = typeof(Rect).FullName;
                        break;
                    }

                    case SerializedPropertyType.AnimationCurve:
                    {
                        var curve = property.animationCurveValue;
                        node.Value = FormatAnimationCurve(curve);
                        node.DebugType = typeof(AnimationCurve).FullName;
                        break;
                    }

                    case SerializedPropertyType.Bounds:
                    {
                        var bounds = property.boundsValue;
                        node.Value = FormatBounds(bounds);
                        node.DebugType = typeof(Bounds).FullName;
                        break;
                    }

                    case SerializedPropertyType.Quaternion:
                    {
                        var quat = property.quaternionValue;
                        node.Value = FormatQuaternion(quat);
                        node.DebugType = typeof(Quaternion).FullName;
                        break;
                    }

                    case SerializedPropertyType.Vector2Int:
                    {
                        var vector2Value = property.vector2IntValue;
                        node.Value = FormatVector2Int(vector2Value);
                        node.DebugType = typeof(Vector2Int).FullName;
                        break;
                    }

                    case SerializedPropertyType.Vector3Int:
                    {
                        var vector3Value = property.vector3IntValue;
                        node.Value = FormatVector3Int(vector3Value);
                        node.DebugType = typeof(Vector3Int).FullName;
                        break;
                    }

                    case SerializedPropertyType.RectInt:
                    {
                        var rectInt = property.rectIntValue;
                        node.Value = FormatRectInt(rectInt);
                        node.DebugType = typeof(RectInt).FullName;
                        break;
                    }

                    case SerializedPropertyType.BoundsInt:
                    {
                        var boundsInt = property.boundsIntValue;
                        node.Value = FormatBoundsInt(boundsInt);
                        node.DebugType = typeof(BoundsInt).FullName;
                        break;
                    }

                    case SerializedPropertyType.Enum:
                    {
                        node.Value = property.enumValueIndex.ToString();

                        if (property.enumNames != null && property.enumValueIndex >= 0 && property.enumValueIndex < property.enumNames.Length)
                        {
                            node.DebugType = property.enumNames[property.enumValueIndex];
                        }
                        else
                        {
                            node.DebugType = "Unknown Enum";
                        }

                        break;
                    }

                    case SerializedPropertyType.LayerMask:
                    {
                        node.Value = property.intValue.ToString();
                        node.DebugType = "LayerMask";
                        break;
                    }

                    case SerializedPropertyType.Character:
                    {
                        node.Value = property.intValue.ToString();
                        node.DebugType = typeof(char).FullName;
                        break;
                    }

                    case SerializedPropertyType.Gradient:
                    {
                        var gradient = property.gradientValue;
                        node.Value = FormatGradient(gradient);
                        node.DebugType = typeof(Gradient).FullName;
                        break;
                    }

                    case SerializedPropertyType.Hash128:
                    {
                        var hash = property.hash128Value;
                        node.Value = hash.ToString();
                        node.DebugType = typeof(Hash128).FullName;
                        break;
                    }

                    case SerializedPropertyType.RenderingLayerMask:
                    {
                        node.Value = property.uintValue.ToString();
                        node.DebugType = "RenderingLayerMask";
                        break;
                    }

                    case SerializedPropertyType.Generic:
                    {
                        // Recursively serialize custom structs/classes
                        SerializeGenericProperty(property, nodesList, node.ChildIndices, ref nextIndex);
                        break;
                    }

                    default:
                    {
                        Debug.LogWarning($"Unsupported property type: {property.propertyType} at path: {property.propertyPath}");
                        break;
                    }
                }
            }

            return currentIndex;
        }

        // Optimized string formatting methods using StringBuilder and efficient string operations
        private static string FormatColor(Color color)
        {
            var sb = StringBuilderCache.Value;
            sb.Clear();
            sb.Append(color.r.ToString(CultureInfo.InvariantCulture));
            sb.Append(ComponentSeparator);
            sb.Append(color.g.ToString(CultureInfo.InvariantCulture));
            sb.Append(ComponentSeparator);
            sb.Append(color.b.ToString(CultureInfo.InvariantCulture));
            sb.Append(ComponentSeparator);
            sb.Append(color.a.ToString(CultureInfo.InvariantCulture));
            return sb.ToString();
        }

        private static string FormatVector2(Vector2 v2)
        {
            var sb = StringBuilderCache.Value;
            sb.Clear();
            sb.Append(v2.x.ToString(CultureInfo.InvariantCulture));
            sb.Append(ComponentSeparator);
            sb.Append(v2.y.ToString(CultureInfo.InvariantCulture));
            return sb.ToString();
        }

        private static string FormatVector3(Vector3 v3)
        {
            var sb = StringBuilderCache.Value;
            sb.Clear();
            sb.Append(v3.x.ToString(CultureInfo.InvariantCulture));
            sb.Append(ComponentSeparator);
            sb.Append(v3.y.ToString(CultureInfo.InvariantCulture));
            sb.Append(ComponentSeparator);
            sb.Append(v3.z.ToString(CultureInfo.InvariantCulture));
            return sb.ToString();
        }

        private static string FormatVector4(Vector4 v4)
        {
            var sb = StringBuilderCache.Value;
            sb.Clear();
            sb.Append(v4.x.ToString(CultureInfo.InvariantCulture));
            sb.Append(ComponentSeparator);
            sb.Append(v4.y.ToString(CultureInfo.InvariantCulture));
            sb.Append(ComponentSeparator);
            sb.Append(v4.z.ToString(CultureInfo.InvariantCulture));
            sb.Append(ComponentSeparator);
            sb.Append(v4.w.ToString(CultureInfo.InvariantCulture));
            return sb.ToString();
        }

        private static string FormatRect(Rect rect)
        {
            var sb = StringBuilderCache.Value;
            sb.Clear();
            sb.Append(rect.x.ToString(CultureInfo.InvariantCulture));
            sb.Append(ComponentSeparator);
            sb.Append(rect.y.ToString(CultureInfo.InvariantCulture));
            sb.Append(ComponentSeparator);
            sb.Append(rect.width.ToString(CultureInfo.InvariantCulture));
            sb.Append(ComponentSeparator);
            sb.Append(rect.height.ToString(CultureInfo.InvariantCulture));
            return sb.ToString();
        }

        private static string FormatQuaternion(Quaternion quat)
        {
            var sb = StringBuilderCache.Value;
            sb.Clear();
            sb.Append(quat.x.ToString(CultureInfo.InvariantCulture));
            sb.Append(ComponentSeparator);
            sb.Append(quat.y.ToString(CultureInfo.InvariantCulture));
            sb.Append(ComponentSeparator);
            sb.Append(quat.z.ToString(CultureInfo.InvariantCulture));
            sb.Append(ComponentSeparator);
            sb.Append(quat.w.ToString(CultureInfo.InvariantCulture));
            return sb.ToString();
        }

        private static string FormatBounds(Bounds bounds)
        {
            var sb = StringBuilderCache.Value;
            sb.Clear();
            sb.Append(bounds.center.x.ToString(CultureInfo.InvariantCulture));
            sb.Append(ComponentSeparator);
            sb.Append(bounds.center.y.ToString(CultureInfo.InvariantCulture));
            sb.Append(ComponentSeparator);
            sb.Append(bounds.center.z.ToString(CultureInfo.InvariantCulture));
            sb.Append(ComponentSeparator);
            sb.Append(bounds.size.x.ToString(CultureInfo.InvariantCulture));
            sb.Append(ComponentSeparator);
            sb.Append(bounds.size.y.ToString(CultureInfo.InvariantCulture));
            sb.Append(ComponentSeparator);
            sb.Append(bounds.size.z.ToString(CultureInfo.InvariantCulture));
            return sb.ToString();
        }

        private static string FormatVector2Int(Vector2Int v2)
        {
            var sb = StringBuilderCache.Value;
            sb.Clear();
            sb.Append(v2.x.ToString());
            sb.Append(ComponentSeparator);
            sb.Append(v2.y.ToString());
            return sb.ToString();
        }

        private static string FormatVector3Int(Vector3Int v3)
        {
            var sb = StringBuilderCache.Value;
            sb.Clear();
            sb.Append(v3.x.ToString());
            sb.Append(ComponentSeparator);
            sb.Append(v3.y.ToString());
            sb.Append(ComponentSeparator);
            sb.Append(v3.z.ToString());
            return sb.ToString();
        }

        private static string FormatRectInt(RectInt rectInt)
        {
            var sb = StringBuilderCache.Value;
            sb.Clear();
            sb.Append(rectInt.x.ToString());
            sb.Append(ComponentSeparator);
            sb.Append(rectInt.y.ToString());
            sb.Append(ComponentSeparator);
            sb.Append(rectInt.width.ToString());
            sb.Append(ComponentSeparator);
            sb.Append(rectInt.height.ToString());
            return sb.ToString();
        }

        private static string FormatBoundsInt(BoundsInt boundsInt)
        {
            var sb = StringBuilderCache.Value;
            sb.Clear();
            sb.Append(boundsInt.position.x.ToString());
            sb.Append(ComponentSeparator);
            sb.Append(boundsInt.position.y.ToString());
            sb.Append(ComponentSeparator);
            sb.Append(boundsInt.position.z.ToString());
            sb.Append(ComponentSeparator);
            sb.Append(boundsInt.size.x.ToString());
            sb.Append(ComponentSeparator);
            sb.Append(boundsInt.size.y.ToString());
            sb.Append(ComponentSeparator);
            sb.Append(boundsInt.size.z.ToString());
            return sb.ToString();
        }

        private static string FormatAnimationCurve(AnimationCurve curve)
        {
            var sb = StringBuilderCache.Value;
            sb.Clear();

            for (var i = 0; i < curve.keys.Length; i++)
            {
                if (i > 0)
                {
                    sb.Append(KeyframeSeparator);
                }

                var keyframe = curve.keys[i];
                sb.Append(keyframe.time.ToString(CultureInfo.InvariantCulture));
                sb.Append(KeyframeComponentSeparator);
                sb.Append(keyframe.value.ToString(CultureInfo.InvariantCulture));
                sb.Append(KeyframeComponentSeparator);
                sb.Append(keyframe.inTangent.ToString(CultureInfo.InvariantCulture));
                sb.Append(KeyframeComponentSeparator);
                sb.Append(keyframe.outTangent.ToString(CultureInfo.InvariantCulture));
            }

            return sb.ToString();
        }

        private static string FormatGradient(Gradient gradient)
        {
            var sb = StringBuilderCache.Value;
            sb.Clear();

            // Serialize color keys
            for (var i = 0; i < gradient.colorKeys.Length; i++)
            {
                if (i > 0)
                {
                    sb.Append(KeyframeSeparator);
                }

                var key = gradient.colorKeys[i];
                sb.Append(key.time.ToString(CultureInfo.InvariantCulture));
                sb.Append(KeyframeComponentSeparator);
                sb.Append(key.color.r.ToString(CultureInfo.InvariantCulture));
                sb.Append(KeyframeComponentSeparator);
                sb.Append(key.color.g.ToString(CultureInfo.InvariantCulture));
                sb.Append(KeyframeComponentSeparator);
                sb.Append(key.color.b.ToString(CultureInfo.InvariantCulture));
            }

            sb.Append(':');

            // Serialize alpha keys
            for (var i = 0; i < gradient.alphaKeys.Length; i++)
            {
                if (i > 0)
                {
                    sb.Append(KeyframeSeparator);
                }

                var key = gradient.alphaKeys[i];
                sb.Append(key.time.ToString(CultureInfo.InvariantCulture));
                sb.Append(KeyframeComponentSeparator);
                sb.Append(key.alpha.ToString(CultureInfo.InvariantCulture));
            }

            // Add mode
            sb.Append(':');
            sb.Append(((int)gradient.mode).ToString());

            return sb.ToString();
        }

        /// <summary>
        /// Serializes the children of a generic property (custom struct or class).
        /// </summary>
        /// <param name="property">The generic property whose children to serialize.</param>
        /// <param name="nodesList">The list to add nodes to.</param>
        /// <param name="childIndices">The list to add child indices to.</param>
        /// <param name="nextIndex">The next available index for new nodes.</param>
        private static void SerializeGenericProperty(SerializedProperty property, List<Node> nodesList, List<int> childIndices, ref int nextIndex)
        {
            var iterator = property.Copy();
            var endProperty = property.GetEndProperty();

            // Enter the first child
            if (iterator.NextVisible(true))
            {
                // Iterate through all child properties
                do
                {
                    // Skip if we've reached the end of this property
                    if (SerializedProperty.EqualContents(iterator, endProperty))
                    {
                        break;
                    }

                    var childIndex = SerializeNode(iterator, nodesList, ref nextIndex);
                    childIndices.Add(childIndex);
                }
                while (iterator.NextVisible(false));
            }
        }

        /// <summary>
        /// Recursively deserializes a node and its children back into a SerializedProperty.
        /// Includes robust error handling for type mismatches and corrupted data.
        /// </summary>
        /// <param name="property">The property to write to.</param>
        /// <param name="node">The node containing the data to deserialize.</param>
        /// <param name="allNodes">The complete list of nodes for resolving child references.</param>
        private static void DeserializeNode(SerializedProperty property, Node node, List<Node> allNodes)
        {
            if (property == null || node == null)
            {
                return;
            }

            // Validate property type matches - gracefully handle schema changes
            if ((int)property.propertyType != node.PropertyType)
            {
                Debug.LogWarning($"Property type mismatch at path '{property.propertyPath}'. Expected {(SerializedPropertyType)node.PropertyType}, but found {property.propertyType}. Skipping deserialization.");
                return;
            }

            if (node.ArraySize != NotAnArray && property.isArray && (SerializedPropertyType)node.PropertyType != SerializedPropertyType.String)
            {
                try
                {
                    property.arraySize = node.ArraySize;

                    for (var i = 0; i < node.ChildIndices.Count && i < property.arraySize; i++)
                    {
                        var childIndex = node.ChildIndices[i];
                        if (childIndex >= 0 && childIndex < allNodes.Count)
                        {
                            var element = property.GetArrayElementAtIndex(i);
                            DeserializeNode(element, allNodes[childIndex], allNodes);
                        }
                        else
                        {
                            Debug.LogWarning($"Invalid child index {childIndex} at array element {i} for property '{property.propertyPath}'");
                        }
                    }
                }
                catch (Exception e)
                {
                    Debug.LogError($"Failed to deserialize array property '{property.propertyPath}': {e.Message}");
                }
            }
            else
            {
                try
                {
                    switch ((SerializedPropertyType)node.PropertyType)
                    {
                        case SerializedPropertyType.Integer:
                        {
                            if (int.TryParse(node.Value, out var intValue))
                            {
                                property.intValue = intValue;
                            }
                            else
                            {
                                Debug.LogWarning($"Failed to parse integer value '{node.Value}' for property '{property.propertyPath}'");
                            }

                            break;
                        }

                        case SerializedPropertyType.Boolean:
                        {
                            if (bool.TryParse(node.Value, out var boolValue))
                            {
                                property.boolValue = boolValue;
                            }
                            else
                            {
                                Debug.LogWarning($"Failed to parse boolean value '{node.Value}' for property '{property.propertyPath}'");
                            }

                            break;
                        }

                        case SerializedPropertyType.Float:
                        {
                            if (float.TryParse(node.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var floatValue))
                            {
                                property.floatValue = floatValue;
                            }
                            else
                            {
                                Debug.LogWarning($"Failed to parse float value '{node.Value}' for property '{property.propertyPath}'");
                            }

                            break;
                        }

                        case SerializedPropertyType.String:
                        {
                            property.stringValue = node.Value ?? string.Empty;
                            break;
                        }

                        case SerializedPropertyType.Color:
                        {
                            if (TryParseColor(node.Value, out var color))
                            {
                                property.colorValue = color;
                            }
                            else
                            {
                                Debug.LogWarning($"Failed to parse color value '{node.Value}' for property '{property.propertyPath}'");
                            }

                            break;
                        }

                        case SerializedPropertyType.ObjectReference:
                        case SerializedPropertyType.ExposedReference:
                        {
                            if (!string.IsNullOrEmpty(node.Value))
                            {
                                if (GlobalObjectId.TryParse(node.Value, out var globalId))
                                {
                                    property.objectReferenceValue = GlobalObjectId.GlobalObjectIdentifierToObjectSlow(globalId);
                                }
                                else
                                {
                                    Debug.LogWarning($"Failed to parse GlobalObjectId '{node.Value}' for property '{property.propertyPath}'");
                                    property.objectReferenceValue = null;
                                }
                            }
                            else
                            {
                                property.objectReferenceValue = null;
                            }

                            break;
                        }

                        case SerializedPropertyType.Vector2:
                        {
                            if (TryParseVector2(node.Value, out var v2))
                            {
                                property.vector2Value = v2;
                            }
                            else
                            {
                                Debug.LogWarning($"Failed to parse Vector2 value '{node.Value}' for property '{property.propertyPath}'");
                            }

                            break;
                        }

                        case SerializedPropertyType.Vector3:
                        {
                            if (TryParseVector3(node.Value, out var v3))
                            {
                                property.vector3Value = v3;
                            }
                            else
                            {
                                Debug.LogWarning($"Failed to parse Vector3 value '{node.Value}' for property '{property.propertyPath}'");
                            }

                            break;
                        }

                        case SerializedPropertyType.Vector4:
                        {
                            if (TryParseVector4(node.Value, out var v4))
                            {
                                property.vector4Value = v4;
                            }
                            else
                            {
                                Debug.LogWarning($"Failed to parse Vector4 value '{node.Value}' for property '{property.propertyPath}'");
                            }

                            break;
                        }

                        case SerializedPropertyType.Rect:
                        {
                            if (TryParseRect(node.Value, out var rect))
                            {
                                property.rectValue = rect;
                            }
                            else
                            {
                                Debug.LogWarning($"Failed to parse Rect value '{node.Value}' for property '{property.propertyPath}'");
                            }

                            break;
                        }

                        case SerializedPropertyType.AnimationCurve:
                        {
                            if (TryParseAnimationCurve(node.Value, out var curve))
                            {
                                property.animationCurveValue = curve;
                            }
                            else
                            {
                                Debug.LogWarning($"Failed to parse AnimationCurve value '{node.Value}' for property '{property.propertyPath}'");
                            }

                            break;
                        }

                        case SerializedPropertyType.Bounds:
                        {
                            if (TryParseBounds(node.Value, out var bounds))
                            {
                                property.boundsValue = bounds;
                            }
                            else
                            {
                                Debug.LogWarning($"Failed to parse Bounds value '{node.Value}' for property '{property.propertyPath}'");
                            }

                            break;
                        }

                        case SerializedPropertyType.Quaternion:
                        {
                            if (TryParseQuaternion(node.Value, out var quat))
                            {
                                property.quaternionValue = quat;
                            }
                            else
                            {
                                Debug.LogWarning($"Failed to parse Quaternion value '{node.Value}' for property '{property.propertyPath}'");
                            }

                            break;
                        }

                        case SerializedPropertyType.Vector2Int:
                        {
                            if (TryParseVector2Int(node.Value, out var v2))
                            {
                                property.vector2IntValue = v2;
                            }
                            else
                            {
                                Debug.LogWarning($"Failed to parse Vector2Int value '{node.Value}' for property '{property.propertyPath}'");
                            }

                            break;
                        }

                        case SerializedPropertyType.Vector3Int:
                        {
                            if (TryParseVector3Int(node.Value, out var v3))
                            {
                                property.vector3IntValue = v3;
                            }
                            else
                            {
                                Debug.LogWarning($"Failed to parse Vector3Int value '{node.Value}' for property '{property.propertyPath}'");
                            }

                            break;
                        }

                        case SerializedPropertyType.RectInt:
                        {
                            if (TryParseRectInt(node.Value, out var rectInt))
                            {
                                property.rectIntValue = rectInt;
                            }
                            else
                            {
                                Debug.LogWarning($"Failed to parse RectInt value '{node.Value}' for property '{property.propertyPath}'");
                            }

                            break;
                        }

                        case SerializedPropertyType.BoundsInt:
                        {
                            if (TryParseBoundsInt(node.Value, out var boundsInt))
                            {
                                property.boundsIntValue = boundsInt;
                            }
                            else
                            {
                                Debug.LogWarning($"Failed to parse BoundsInt value '{node.Value}' for property '{property.propertyPath}'");
                            }

                            break;
                        }

                        case SerializedPropertyType.Enum:
                        {
                            if (int.TryParse(node.Value, out var enumValue))
                            {
                                property.enumValueIndex = enumValue;
                            }
                            else
                            {
                                Debug.LogWarning($"Failed to parse enum value '{node.Value}' for property '{property.propertyPath}'");
                            }

                            break;
                        }

                        case SerializedPropertyType.LayerMask:
                        {
                            if (int.TryParse(node.Value, out var layerValue))
                            {
                                property.intValue = layerValue;
                            }
                            else
                            {
                                Debug.LogWarning($"Failed to parse LayerMask value '{node.Value}' for property '{property.propertyPath}'");
                            }

                            break;
                        }

                        case SerializedPropertyType.Character:
                        {
                            if (int.TryParse(node.Value, out var charValue))
                            {
                                property.intValue = charValue;
                            }
                            else
                            {
                                Debug.LogWarning($"Failed to parse Character value '{node.Value}' for property '{property.propertyPath}'");
                            }

                            break;
                        }

                        case SerializedPropertyType.Gradient:
                        {
                            if (TryParseGradient(node.Value, out var gradient))
                            {
                                property.gradientValue = gradient;
                            }
                            else
                            {
                                Debug.LogWarning($"Failed to parse Gradient value '{node.Value}' for property '{property.propertyPath}'");
                            }

                            break;
                        }

                        case SerializedPropertyType.Hash128:
                        {
                            if (TryParseHash128(node.Value, out var hash))
                            {
                                property.hash128Value = hash;
                            }
                            else
                            {
                                Debug.LogWarning($"Failed to parse Hash128 value '{node.Value}' for property '{property.propertyPath}'");
                            }

                            break;
                        }

                        case SerializedPropertyType.RenderingLayerMask:
                        {
                            if (uint.TryParse(node.Value, out var renderingLayerValue))
                            {
                                property.uintValue = renderingLayerValue;
                            }
                            else
                            {
                                Debug.LogWarning($"Failed to parse RenderingLayerMask value '{node.Value}' for property '{property.propertyPath}'");
                            }

                            break;
                        }

                        case SerializedPropertyType.Generic:
                        {
                            DeserializeGenericProperty(property, node, allNodes);
                            break;
                        }
                    }
                }
                catch (Exception e)
                {
                    Debug.LogError($"Failed to deserialize property '{property.propertyPath}': {e.Message}");
                }
            }
        }

        /// <summary>
        /// Deserializes the children of a generic property (custom struct or class).
        /// Uses cached dictionary to reduce allocations.
        /// </summary>
        /// <param name="property">The generic property to write children to.</param>
        /// <param name="node">The node containing child indices.</param>
        /// <param name="allNodes">The complete list of nodes for resolving child references.</param>
        private static void DeserializeGenericProperty(SerializedProperty property, Node node, List<Node> allNodes)
        {
            if (node.ChildIndices == null || node.ChildIndices.Count == 0)
            {
                return;
            }

            // Use cached dictionary to reduce allocations
            var childProperties = ChildPropertyCache.Value;
            childProperties.Clear();

            var iterator = property.Copy();
            var endProperty = property.GetEndProperty();

            // Collect all child properties
            if (iterator.NextVisible(true))
            {
                do
                {
                    if (SerializedProperty.EqualContents(iterator, endProperty))
                    {
                        break;
                    }

                    childProperties[iterator.propertyPath] = iterator.Copy();
                }
                while (iterator.NextVisible(false));
            }

            // Match and deserialize children by property path
            foreach (var childIndex in node.ChildIndices)
            {
                if (childIndex >= 0 && childIndex < allNodes.Count)
                {
                    var childNode = allNodes[childIndex];
                    if (childProperties.TryGetValue(childNode.PropertyPath, out var childProperty))
                    {
                        DeserializeNode(childProperty, childNode, allNodes);
                    }
                }
                else
                {
                    Debug.LogWarning($"Invalid child index {childIndex} for property '{property.propertyPath}'");
                }
            }
        }

        // Unity-compatible parsing methods optimized for performance
        private static bool TryParseColor(string value, out Color result)
        {
            result = default;
            if (string.IsNullOrEmpty(value))
            {
                return false;
            }

            var parts = value.Split(ComponentSeparator);
            if (parts.Length != 4)
            {
                return false;
            }

            if (float.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var r) &&
                float.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var g) &&
                float.TryParse(parts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out var b) &&
                float.TryParse(parts[3], NumberStyles.Float, CultureInfo.InvariantCulture, out var a))
            {
                result = new Color(r, g, b, a);
                return true;
            }

            return false;
        }

        private static bool TryParseVector2(string value, out Vector2 result)
        {
            result = default;
            if (string.IsNullOrEmpty(value))
            {
                return false;
            }

            var parts = value.Split(ComponentSeparator);
            if (parts.Length != 2)
            {
                return false;
            }

            if (float.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var x) &&
                float.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var y))
            {
                result = new Vector2(x, y);
                return true;
            }

            return false;
        }

        private static bool TryParseVector3(string value, out Vector3 result)
        {
            result = default;
            if (string.IsNullOrEmpty(value))
            {
                return false;
            }

            var parts = value.Split(ComponentSeparator);
            if (parts.Length != 3)
            {
                return false;
            }

            if (float.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var x) &&
                float.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var y) &&
                float.TryParse(parts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out var z))
            {
                result = new Vector3(x, y, z);
                return true;
            }

            return false;
        }

        private static bool TryParseVector4(string value, out Vector4 result)
        {
            result = default;
            if (string.IsNullOrEmpty(value))
            {
                return false;
            }

            var parts = value.Split(ComponentSeparator);
            if (parts.Length != 4)
            {
                return false;
            }

            if (float.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var x) &&
                float.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var y) &&
                float.TryParse(parts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out var z) &&
                float.TryParse(parts[3], NumberStyles.Float, CultureInfo.InvariantCulture, out var w))
            {
                result = new Vector4(x, y, z, w);
                return true;
            }

            return false;
        }

        private static bool TryParseRect(string value, out Rect result)
        {
            result = default;
            if (string.IsNullOrEmpty(value))
            {
                return false;
            }

            var parts = value.Split(ComponentSeparator);
            if (parts.Length != 4)
            {
                return false;
            }

            if (float.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var x) &&
                float.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var y) &&
                float.TryParse(parts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out var width) &&
                float.TryParse(parts[3], NumberStyles.Float, CultureInfo.InvariantCulture, out var height))
            {
                result = new Rect(x, y, width, height);
                return true;
            }

            return false;
        }

        private static bool TryParseQuaternion(string value, out Quaternion result)
        {
            result = default;
            if (string.IsNullOrEmpty(value))
            {
                return false;
            }

            var parts = value.Split(ComponentSeparator);
            if (parts.Length != 4)
            {
                return false;
            }

            if (float.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var x) &&
                float.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var y) &&
                float.TryParse(parts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out var z) &&
                float.TryParse(parts[3], NumberStyles.Float, CultureInfo.InvariantCulture, out var w))
            {
                result = new Quaternion(x, y, z, w);
                return true;
            }

            return false;
        }

        private static bool TryParseBounds(string value, out Bounds result)
        {
            result = default;
            if (string.IsNullOrEmpty(value))
            {
                return false;
            }

            var parts = value.Split(ComponentSeparator);
            if (parts.Length != 6)
            {
                return false;
            }

            if (float.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var centerX) &&
                float.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var centerY) &&
                float.TryParse(parts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out var centerZ) &&
                float.TryParse(parts[3], NumberStyles.Float, CultureInfo.InvariantCulture, out var sizeX) &&
                float.TryParse(parts[4], NumberStyles.Float, CultureInfo.InvariantCulture, out var sizeY) &&
                float.TryParse(parts[5], NumberStyles.Float, CultureInfo.InvariantCulture, out var sizeZ))
            {
                result = new Bounds(new Vector3(centerX, centerY, centerZ), new Vector3(sizeX, sizeY, sizeZ));
                return true;
            }

            return false;
        }

        private static bool TryParseVector2Int(string value, out Vector2Int result)
        {
            result = default;
            if (string.IsNullOrEmpty(value))
            {
                return false;
            }

            var parts = value.Split(ComponentSeparator);
            if (parts.Length != 2)
            {
                return false;
            }

            if (int.TryParse(parts[0], out var x) && int.TryParse(parts[1], out var y))
            {
                result = new Vector2Int(x, y);
                return true;
            }

            return false;
        }

        private static bool TryParseVector3Int(string value, out Vector3Int result)
        {
            result = default;
            if (string.IsNullOrEmpty(value))
            {
                return false;
            }

            var parts = value.Split(ComponentSeparator);
            if (parts.Length != 3)
            {
                return false;
            }

            if (int.TryParse(parts[0], out var x) && int.TryParse(parts[1], out var y) && int.TryParse(parts[2], out var z))
            {
                result = new Vector3Int(x, y, z);
                return true;
            }

            return false;
        }

        private static bool TryParseRectInt(string value, out RectInt result)
        {
            result = default;
            if (string.IsNullOrEmpty(value))
            {
                return false;
            }

            var parts = value.Split(ComponentSeparator);
            if (parts.Length != 4)
            {
                return false;
            }

            if (int.TryParse(parts[0], out var x) && int.TryParse(parts[1], out var y) &&
                int.TryParse(parts[2], out var width) && int.TryParse(parts[3], out var height))
            {
                result = new RectInt(x, y, width, height);
                return true;
            }

            return false;
        }

        private static bool TryParseBoundsInt(string value, out BoundsInt result)
        {
            result = default;
            if (string.IsNullOrEmpty(value))
            {
                return false;
            }

            var parts = value.Split(ComponentSeparator);
            if (parts.Length != 6)
            {
                return false;
            }

            if (int.TryParse(parts[0], out var posX) && int.TryParse(parts[1], out var posY) && int.TryParse(parts[2], out var posZ) &&
                int.TryParse(parts[3], out var sizeX) && int.TryParse(parts[4], out var sizeY) && int.TryParse(parts[5], out var sizeZ))
            {
                result = new BoundsInt(new Vector3Int(posX, posY, posZ), new Vector3Int(sizeX, sizeY, sizeZ));
                return true;
            }

            return false;
        }

        private static bool TryParseAnimationCurve(string value, out AnimationCurve result)
        {
            result = new AnimationCurve();
            if (string.IsNullOrEmpty(value))
            {
                return true; // Empty curve is valid
            }

            try
            {
                var keyframeStrings = value.Split(KeyframeSeparator);
                var keyframes = new List<Keyframe>();

                foreach (var kfString in keyframeStrings)
                {
                    if (!string.IsNullOrEmpty(kfString))
                    {
                        var kfParts = kfString.Split(KeyframeComponentSeparator);
                        if (kfParts.Length == 4 &&
                            float.TryParse(kfParts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var time) &&
                            float.TryParse(kfParts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var keyValue) &&
                            float.TryParse(kfParts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out var inTangent) &&
                            float.TryParse(kfParts[3], NumberStyles.Float, CultureInfo.InvariantCulture, out var outTangent))
                        {
                            keyframes.Add(new Keyframe(time, keyValue, inTangent, outTangent));
                        }
                        else
                        {
                            return false; // Invalid keyframe format
                        }
                    }
                }

                result = new AnimationCurve(keyframes.ToArray());
                return true;
            }
            catch
            {
                result = new AnimationCurve();
                return false;
            }
        }

        private static bool TryParseGradient(string value, out Gradient result)
        {
            result = new Gradient();
            if (string.IsNullOrEmpty(value))
            {
                return true; // Empty gradient is valid
            }

            try
            {
                var parts = value.Split(':');
                if (parts.Length != 3)
                {
                    return false;
                }

                var colorKeys = new List<GradientColorKey>();
                var alphaKeys = new List<GradientAlphaKey>();

                // Parse color keys
                if (!string.IsNullOrEmpty(parts[0]))
                {
                    var colorKeyStrings = parts[0].Split(KeyframeSeparator);
                    foreach (var keyString in colorKeyStrings)
                    {
                        if (!string.IsNullOrEmpty(keyString))
                        {
                            var keyParts = keyString.Split(KeyframeComponentSeparator);
                            if (keyParts.Length == 4 &&
                                float.TryParse(keyParts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var time) &&
                                float.TryParse(keyParts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var r) &&
                                float.TryParse(keyParts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out var g) &&
                                float.TryParse(keyParts[3], NumberStyles.Float, CultureInfo.InvariantCulture, out var b))
                            {
                                colorKeys.Add(new GradientColorKey(new Color(r, g, b), time));
                            }
                            else
                            {
                                return false;
                            }
                        }
                    }
                }

                // Parse alpha keys
                if (!string.IsNullOrEmpty(parts[1]))
                {
                    var alphaKeyStrings = parts[1].Split(KeyframeSeparator);
                    foreach (var keyString in alphaKeyStrings)
                    {
                        if (!string.IsNullOrEmpty(keyString))
                        {
                            var keyParts = keyString.Split(KeyframeComponentSeparator);
                            if (keyParts.Length == 2 &&
                                float.TryParse(keyParts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var time) &&
                                float.TryParse(keyParts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var alpha))
                            {
                                alphaKeys.Add(new GradientAlphaKey(alpha, time));
                            }
                            else
                            {
                                return false;
                            }
                        }
                    }
                }

                // Parse mode
                if (int.TryParse(parts[2], out var modeInt) && Enum.IsDefined(typeof(GradientMode), modeInt))
                {
                    result.mode = (GradientMode)modeInt;
                }
                else
                {
                    return false;
                }

                // Set the keys
                result.colorKeys = colorKeys.ToArray();
                result.alphaKeys = alphaKeys.ToArray();

                return true;
            }
            catch
            {
                result = new Gradient();
                return false;
            }
        }

        private static bool TryParseHash128(string value, out Hash128 result)
        {
            result = default;
            if (string.IsNullOrEmpty(value))
            {
                return false;
            }

            try
            {
                result = Hash128.Parse(value);
                return true;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Represents a single node in the flattened serialization structure.
        /// Each node stores the data for one SerializedProperty and references to its children by index.
        /// </summary>
        [Serializable]
        public class Node : IEquatable<Node>, IComparable<Node>
        {
            /// <summary>
            /// Indices of child nodes in the flat list structure.
            /// </summary>
            public List<int> ChildIndices = new();

            /// <summary>
            /// The property path of the original SerializedProperty.
            /// </summary>
            public string PropertyPath;

            /// <summary>
            /// The type of the SerializedProperty.
            /// </summary>
            public int PropertyType;

            /// <summary>
            /// The actual C# type name for debugging purposes.
            /// </summary>
            public string DebugType;

            /// <summary>
            /// The serialized value stored as a string.
            /// </summary>
            public string Value;

            /// <summary>
            /// The size of the array if this property represents an array (>= 0), or NotAnArray if not an array.
            /// </summary>
            public int ArraySize;

            /// <inheritdoc/>
            public bool Equals(Node other)
            {
                if (other is null)
                {
                    return false;
                }

                if (ReferenceEquals(this, other))
                {
                    return true;
                }

                return this.PropertyPath == other.PropertyPath && this.PropertyType == other.PropertyType && this.DebugType == other.DebugType &&
                    this.Value == other.Value && this.ArraySize == other.ArraySize && this.ChildIndices.SequenceEqual(other.ChildIndices);
            }

            /// <inheritdoc/>
            public override bool Equals(object obj)
            {
                return this.Equals(obj as Node);
            }

            /// <inheritdoc/>
            [SuppressMessage("ReSharper", "NonReadonlyMemberInGetHashCode", Justification = "Unity serialization dictates it's not readonly")]
            public override int GetHashCode()
            {
                unchecked
                {
                    var hash = 17;
                    hash = (hash * 31) + (this.PropertyPath?.GetHashCode() ?? 0);
                    hash = (hash * 31) + this.PropertyType.GetHashCode();
                    hash = (hash * 31) + (this.DebugType?.GetHashCode() ?? 0);
                    hash = (hash * 31) + (this.Value?.GetHashCode() ?? 0);
                    hash = (hash * 31) + this.ArraySize.GetHashCode();
                    foreach (var childIndex in this.ChildIndices)
                    {
                        hash = (hash * 31) + childIndex.GetHashCode();
                    }

                    return hash;
                }
            }

            /// <inheritdoc/>
            public int CompareTo(Node other)
            {
                if (other is null)
                {
                    return 1;
                }

                // Compare by property path first (most meaningful for sorting)
                var pathComparison = string.Compare(this.PropertyPath, other.PropertyPath, StringComparison.Ordinal);
                if (pathComparison != 0)
                {
                    return pathComparison;
                }

                // Then by property type
                var typeComparison = this.PropertyType.CompareTo(other.PropertyType);
                if (typeComparison != 0)
                {
                    return typeComparison;
                }

                // Then by value
                var valueComparison = string.Compare(this.Value, other.Value, StringComparison.Ordinal);
                if (valueComparison != 0)
                {
                    return valueComparison;
                }

                // Then by array size
                var arraySizeComparison = this.ArraySize.CompareTo(other.ArraySize);
                if (arraySizeComparison != 0)
                {
                    return arraySizeComparison;
                }

                // Finally by child count
                return this.ChildIndices.Count.CompareTo(other.ChildIndices.Count);
            }
        }
    }
}