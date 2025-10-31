// <copyright file="StateSelectNode.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Authoring.Nodes.States
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics.CodeAnalysis;
    using System.Linq;
    using BovineLabs.Core.Collections;
    using BovineLabs.Grove.Authoring;
    using BovineLabs.Grove.Authoring.Nodes;
    using BovineLabs.Grove.Authoring.Nodes.Graph;
    using BovineLabs.Grove.States;
    using Unity.Entities;
    using UnityEditor;
    using UnityEditor.Experimental.GraphView;
    using UnityEngine;
    using UnityEngine.Assertions;
    using UnityEngine.Pool;
    using UnityEngine.UIElements;
    using Object = UnityEngine.Object;

    [Node((int)ExecutionType.StateSelect, typeof(IDefaultStateNode))]
    public abstract class StateSelectNode<TAsset> : ExecutionNode, ILinkedGraphs<TAsset>
        where TAsset : GraphAsset
    {
        public List<KeyAsset> States = new();

        public abstract short CurrentStateKey { get; }

        public abstract short PreviousStateKey { get; }

        /// <inheritdoc />
        public IEnumerable<TAsset> LinkedGraphs => this.States.Select(s => s.Asset);

        public abstract Dictionary<int, string> GetStates();

        /// <inheritdoc/>
        public override void AddDependencies(IBaker baker, HashSet<Object> visited)
        {
            base.AddDependencies(baker, visited);

            foreach (var state in this.States)
            {
                // TODO infinite loop check required here?
                GraphBaker.AddGraphDependencies(baker, state.Asset, visited);
            }
        }

        protected sealed override INodeElement CreateElement()
        {
            return new StateSelectNodeElement<TAsset>(this);
        }

        [Serializable]
        public struct KeyAsset : IEquatable<KeyAsset>
        {
            [HideInInspector]
            public NameValue Identifier;
            public TAsset Asset;

            public bool Equals(KeyAsset other)
            {
                return this.Identifier.Value.Equals(other.Identifier.Value);
            }

            public override int GetHashCode()
            {
                return this.Identifier.Value.GetHashCode();
            }
        }

        [Serializable]
        public struct NameValue : IEquatable<NameValue>
        {
            public string Name;
            public int Value;

            public NameValue(string name, int value)
            {
                this.Name = name;
                this.Value = value;
            }

            /// <inheritdoc/>
            public override string ToString()
            {
                return $"Name={this.Name}, Value={this.Value}";
            }

            public bool Equals(NameValue other)
            {
                return this.Value == other.Value;
            }

            public override int GetHashCode()
            {
                return this.Value;
            }
        }
    }

    [SuppressMessage("StyleCop.CSharp.MaintainabilityRules", "SA1402:File may only contain a single type", Justification = "Convenience")]
    [SuppressMessage("StyleCop.CSharp.DocumentationRules", "SA1600:Elements should be documented", Justification = "Convenience")]
    public sealed class StateSelectNodeElement<TAsset> : ExecutionNodeElement<StateSelectData>
        where TAsset : GraphAsset
    {
        private const string ActionPrefix = "Execution";

        private readonly StateSelectNode<TAsset> data;
        private readonly List<List<(GraphPort Input, GraphPort Output)>> ports = new();

        private readonly List<TAsset> assetCache = new();

        public StateSelectNodeElement(StateSelectNode<TAsset> data)
            : base(data)
        {
            this.data = data;
        }

        public override void RefreshSerializedData()
        {
            base.RefreshSerializedData();

            Assert.AreEqual(this.assetCache.Count, this.data.States.Count);
            Assert.AreEqual(this.assetCache.Count, this.ports.Count);

            var rebuild = false;

            using var listPool = ListPool<GraphElement>.Get(out var toDeleteList);

            for (var index = 0; index < this.assetCache.Count; index++)
            {
                if (this.assetCache[index] == this.data.States[index].Asset)
                {
                    continue;
                }

                rebuild = true;
                this.assetCache[index] = this.data.States[index].Asset;

                // Remove old ports and connections
                foreach (var port in this.ports[index])
                {
                    NodeUtil.AddPortAndConnectionsElements(toDeleteList, port.Input);
                    NodeUtil.AddPortAndConnectionsElements(toDeleteList, port.Output);
                }

                this.ports[index].Clear();

                // New asset we need to rebuild for
                this.CreatePortsFor(this.data.States[index], index);
            }

            if (rebuild)
            {
                this.GraphView.DeleteElements(toDeleteList);

                this.RefreshPorts();

                // Hidden ports get their style reset annoyingly
                // this.hiddenPort.style.visibility = Visibility.Hidden;
                foreach (var h in this.inputContainer.Query<GraphPort>().ToList())
                {
                    if (h.portType == typeof(HiddenPort))
                    {
                        h.HidePort();
                    }
                }

                foreach (var h in this.outputContainer.Query<GraphPort>().ToList())
                {
                    if (h.portType == typeof(HiddenPort))
                    {
                        h.HidePort();
                    }
                }
            }
        }

        /// <inheritdoc />
        protected override void OnDefineNode()
        {
            base.OnDefineNode();
            this.DefineNodes();
        }

        protected override void Init(ref BlobBuilder builder, ref StateSelectData execution, GraphBuildState state)
        {
            var states = new Dictionary<int, TAsset>();

            foreach (var s in this.data.States)
            {
                if (!states.TryAdd(s.Identifier.Value, s.Asset))
                {
                    Debug.LogError($"Multiple states with same key ({s.Identifier}) are attempting to be added on {this.data}.\n{string.Join(',', states.Select(k => k.Key))}\n{string.Join(',', this.data.States.Select(k => k.Identifier))}");
                }
            }

            execution.CurrentStateKey = this.data.CurrentStateKey;
            execution.PreviousStateKey = this.data.PreviousStateKey;

            var map = builder.AllocateHashMap(ref execution.Executions, this.data.States.Count);
            var onEnter = builder.AllocateHashMap(ref execution.OnEnter, states.Count);
            var onExit = builder.AllocateHashMap(ref execution.OnExit, states.Count);

            foreach (var (key, asset) in states)
            {
                ref var ex = ref map.AddUnique(key);

                if (asset)
                {
                    ref var enter = ref onEnter.AddUnique(key);
                    ref var exit = ref onExit.AddUnique(key);

                    this.LinkToAsset<TAsset, GraphInputNodeElement>(ref builder, state, asset, ref ex);
                    this.LinkToAsset<TAsset, StateEnterNodeElement>(ref builder, state, asset, ref enter);
                    this.LinkToAsset<TAsset, StateExitNodeElement>(ref builder, state, asset, ref exit);
                }
                else
                {
                    var index = this.data.States.FindIndex(s => s.Identifier.Value == key);
                    if (index != -1)
                    {
                        var localPorts = this.ports[index];
                        Assert.AreEqual(1, localPorts.Count);
                        NodeUtil.AllocateExecution(ref builder, ref ex, state, localPorts[0].Output);
                    }
                }
            }
        }

        private void DefineNodes()
        {
            this.assetCache.Clear();
            this.AddOutputHiddenPort();

            var states = this.data.GetStates();

            var unique = new HashSet<StateSelectNode<TAsset>.NameValue>();

            // Remove old states
            for (var index = this.data.States.Count - 1; index >= 0; index--)
            {
                var state = this.data.States[index];

                if (unique.Add(state.Identifier) && states.ContainsKey(state.Identifier.Value))
                {
                    continue;
                }

                this.data.States.RemoveAt(index);
            }

            // Update name values and add any missing states
            foreach (var state in states)
            {
                var index = this.data.States.FindIndex(s => s.Identifier.Value == state.Key);

                if (index != -1)
                {
                    // Update name if it was changed
                    var s = this.data.States[index];
                    s.Identifier.Name = state.Value;
                    this.data.States[index] = s;
                }
                else
                {
                    this.data.States.Add(new StateSelectNode<TAsset>.KeyAsset
                    {
                        Identifier = new StateSelectNode<TAsset>.NameValue(state.Value, state.Key),
                    });
                }
            }

            this.data.States.Sort((k1, k2) => k1.Identifier.Value.CompareTo(k2.Identifier.Value));

            for (var index = 0; index < this.data.States.Count; index++)
            {
                var state = this.data.States[index];

                var localPorts = new List<(GraphPort Input, GraphPort Output)>();
                this.ports.Add(localPorts);

                this.assetCache.Add(state.Asset);

                this.CreatePortsFor(state, index);
            }
        }

        private void CreatePortsFor(StateSelectNode<TAsset>.KeyAsset state, int index)
        {
            var localPorts = this.ports[index];
            localPorts.Clear();

            var startIndex = 1;
            for (var i = 0; i < index; i++)
            {
                startIndex += this.ports[i].Count;
            }

            if (state.Asset)
            {
                var path = AssetDatabase.GetAssetPath(state.Asset);
                var childAssets = AssetDatabase.LoadAllAssetRepresentationsAtPath(path);

                var outputs = childAssets.OfType<GraphOutputNode>().OrderBy(o => o.Bounds.y).ToArray();

                if (outputs.Length == 0)
                {
                    var input = this.AddInputHiddenPort(startIndex);
                    var outputPort = this.AddOutputTextPort(state.Identifier.Name, index: startIndex);
                    localPorts.Add((input, outputPort));
                }
                else
                {
                    for (var i = 0; i < outputs.Length; i++)
                    {
                        var output = outputs[i];
                        var input = i == 0 ? this.AddInputTextPort(state.Identifier.Name, startIndex) : this.AddInputHiddenPort(startIndex + i);
                        var globalId = GlobalObjectId.GetGlobalObjectIdSlow(output);
                        var outputPort = this.AddOutputExecutionPort(output.Name, $"{globalId.ToString()}", index: startIndex + i);
                        localPorts.Add((input, outputPort));
                    }
                }
            }
            else
            {
                var input = this.AddInputHiddenPort(startIndex);
                var outputPort = this.AddOutputExecutionPort(state.Identifier.Name, $"{ActionPrefix}{index}", index: startIndex);
                localPorts.Add((input, outputPort));
            }
        }
    }
}