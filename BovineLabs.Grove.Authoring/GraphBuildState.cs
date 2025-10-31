// <copyright file="GraphBuildState.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Authoring
{
    using System;
    using System.Collections.Generic;
    using System.Reflection;
    using System.Text;
    using BovineLabs.Core.Editor.Helpers;
    using BovineLabs.Core.Utility;
    using BovineLabs.Grove.Authoring.Nodes;
    using BovineLabs.Grove.Authoring.Nodes.Graph;
    using BovineLabs.Grove.Authoring.Views;
    using BovineLabs.Grove.Core;
    using NUnit.Framework;
    using Unity.Collections.LowLevel.Unsafe;
    using UnityEditor;
    using UnityEngine;

    public unsafe class GraphBuildState
    {
        // TODO should probably protect these
        public readonly Dictionary<GraphOutputNodeElement, List<IntPtr>> OutputLinks = new();
        public readonly Dictionary<GraphVariantNode, int> Variants;
        public readonly Dictionary<GraphAsset, GraphViewBase<GraphAsset>> GraphViewCache;

        private readonly Dictionary<BaseNode, List<SerializedValue>> instanceValues;
        private readonly HashSet<GraphAsset> loopProtection;
        private readonly List<GraphAsset> loopStack;

        private readonly Dictionary<BaseNode, IntPtr> createdNodes;
        private readonly Dictionary<BaseNode, IntPtr> debugDataNodes;
        private readonly Dictionary<BaseNode, IntPtr> debugExecuteNodes;

        private GraphBuildState(
            Dictionary<GraphVariantNode, int> variants, Dictionary<BaseNode, List<SerializedValue>> instanceValues,
            Dictionary<GraphAsset, GraphViewBase<GraphAsset>> graphViewCache, HashSet<GraphAsset> loop,
            List<GraphAsset> loopStack, Dictionary<BaseNode, IntPtr> createdNodes, Dictionary<BaseNode, IntPtr> debugDataNodes,
            Dictionary<BaseNode, IntPtr> debugExecuteNodes)
        {
            this.Variants = variants;
            this.instanceValues = instanceValues;
            this.GraphViewCache = graphViewCache;
            this.loopProtection = loop;
            this.loopStack = loopStack;
            this.createdNodes = createdNodes;
            this.debugDataNodes = debugDataNodes;
            this.debugExecuteNodes = debugExecuteNodes;
        }

        internal IReadOnlyDictionary<BaseNode, IntPtr> CreatedNodes => this.createdNodes;

        internal IReadOnlyDictionary<BaseNode, IntPtr> DebugDataNodes => this.debugDataNodes;

        internal IReadOnlyDictionary<BaseNode, IntPtr> DebugExecuteNodes => this.debugExecuteNodes;

        internal static GraphBuildState New(Dictionary<GraphVariantNode, int> variants, Dictionary<BaseNode, List<SerializedValue>> instanceValues,
            Dictionary<GraphAsset, GraphViewBase<GraphAsset>> graphViewCache)
        {
            return new GraphBuildState(variants, instanceValues, graphViewCache, new(), new(), new(), new(), new());
        }

        internal GraphBuildState Clone()
        {
            return new GraphBuildState(this.Variants, this.instanceValues, this.GraphViewCache, this.loopProtection, this.loopStack, this.createdNodes,
                this.debugDataNodes, this.debugExecuteNodes);
        }

        internal bool TryGetNode(BaseNode baseNode, out IntPtr ptr)
        {
            return this.createdNodes.TryGetValue(baseNode, out ptr);
        }

        internal void AddNode<T>(BaseNode baseNode, ref T r)
            where T : unmanaged
        {
            var ptr = new IntPtr(UnsafeUtility.AddressOf(ref r));
            this.createdNodes.Add(baseNode, ptr);
        }

        internal InstanceChanges ApplyInstanceValues(BaseNode data)
        {
            var instanceChanges = new InstanceChanges();

            if (!this.instanceValues.TryGetValue(data, out var values))
            {
                return instanceChanges;
            }

            foreach (var v in values)
            {
                if (TryApplyInstanceValue(data, v, out var oldValue))
                {
                    if (!instanceChanges.OriginalValues.TryAdd(v.TargetPropertyPath, oldValue))
                    {
                        Debug.LogWarning($"Trying to add duplicate instance fields {v.TargetPropertyPath} on node {data.name}");
                    }
                }
            }

            return instanceChanges;
        }

        internal void RevertInstanceValues(BaseNode node, InstanceChanges instanceChanges)
        {
            foreach (var v in instanceChanges.OriginalValues)
            {
                var so = new SerializedObject(node);
                SerializedValue.Deserialize(so, v.Value);
                so.ApplyModifiedProperties();
            }
        }

        internal bool PushLoopCheck(GraphAsset asset)
        {
            if (!this.loopProtection.Add(asset))
            {
                var sb = new StringBuilder("Infinite loop detected, ");
                sb.Append($"{asset.name} <- ");

                for (var i = this.loopStack.Count - 1; i >= 0; i--)
                {
                    sb.Append($"{this.loopStack[i].name}");

                    if (this.loopStack[i] != asset)
                    {
                        sb.Append(" <- ");
                    }
                    else
                    {
                        break;
                    }
                }

                Debug.LogError(sb.ToString());

                return false;
            }

            this.loopStack.Add(asset);
            return true;
        }

        internal void RemoveLoopCheck(GraphAsset asset)
        {
            var result = this.loopProtection.Remove(asset);
            Assert.IsTrue(result);

            Assert.AreEqual(asset, this.loopStack[^1]);
            this.loopStack.RemoveAt(this.loopStack.Count - 1);
        }

        internal void AddExecutionNode<TExecution>(BaseNode baseNode, ref ExecutionHeader ptr)
            where TExecution : unmanaged
        {
            // if (!typeof(IDebug).IsAssignableFrom(typeof(TExecution)))
            // {
            //     return;
            // }
            //
            // if (!this.debugExecuteNodes.TryAdd(baseNode, new IntPtr(UnsafeUtility.AddressOf(ref ptr))))
            // {
            //     Debug.LogError("Invalid state");
            // }
        }

        internal void AddDataNode<TData, TReturn>(BaseNode baseNode, ref DataHeader<TReturn> ptr)
            where TData : unmanaged
            where TReturn : unmanaged
        {
            // if (!typeof(IDebug).IsAssignableFrom(typeof(TData)))
            // {
            //     return;
            // }
            //
            // if (!this.debugDataNodes.TryAdd(baseNode, new IntPtr(UnsafeUtility.AddressOf(ref ptr))))
            // {
            //     Debug.LogError("Invalid state");
            // }
        }

        private static bool TryApplyInstanceValue(BaseNode node, SerializedValue value, out SerializedValue oldValue)
        {
            var so = new SerializedObject(node);
            var property = so.FindProperty(value.TargetPropertyPath);
            if (property == null)
            {
                oldValue = null;
                return false;
            }

            oldValue = SerializedValue.Serialize(property);
            SerializedValue.Deserialize(property, value);
            so.ApplyModifiedProperties();

            return true;
        }

        internal class InstanceChanges
        {
            public readonly Dictionary<string, SerializedValue> OriginalValues = new();
        }
    }
}