// // <copyright file="StateSwitchNode.cs" company="BovineLabs">
// //     Copyright (c) BovineLabs. All rights reserved.
// // </copyright>
//
// namespace BovineLabs.Grove.Authoring.Nodes.States
// {
//     using System;
//     using System.Collections.Generic;
//     using System.Diagnostics.CodeAnalysis;
//     using BovineLabs.Core.Collections;
//     using BovineLabs.Grove.States;
//     using Unity.Entities;
//     using UnityEngine.Assertions;
//
//     [Node((int)ExecutionType.StateSwitch, typeof(IDefaultStateNode))]
//     public abstract class StateSwitchNode<TAsset> : ExecutionNode, ILinkedGraphs<TAsset>
//         where TAsset : GraphAsset
//     {
//         public List<NameValue> States = new();
//
//         public abstract short CurrentStateKey { get; }
//
//         /// <inheritdoc/>
//         IEnumerable<TAsset> ILinkedGraphs<TAsset>.LinkedGraphs { get; } = Array.Empty<TAsset>();
//
//         public abstract Dictionary<int, string> GetStates();
//
//         protected sealed override INodeElement CreateElement()
//         {
//             return new StateSwitchNodeElement<TAsset>(this);
//         }
//
//         [Serializable]
//         public struct NameValue
//         {
//             public string Name;
//             public int Value;
//
//             public NameValue(string name, int value)
//             {
//                 this.Name = name;
//                 this.Value = value;
//             }
//         }
//     }
//
//     [SuppressMessage("StyleCop.CSharp.MaintainabilityRules", "SA1402:File may only contain a single type", Justification = "Convenience")]
//     [SuppressMessage("StyleCop.CSharp.DocumentationRules", "SA1600:Elements should be documented", Justification = "Convenience")]
//     public sealed class StateSwitchNodeElement<TAsset> : ExecutionNodeElement<StateSwitchData>
//         where TAsset : GraphAsset
//     {
//         private const string ActionPrefix = "Execution";
//
//         private readonly StateSwitchNode<TAsset> data;
//         private readonly List<List<(GraphPort Input, GraphPort Output)>> ports = new();
//
//         public StateSwitchNodeElement(StateSwitchNode<TAsset> data)
//             : base(data)
//         {
//             this.data = data;
//         }
//
//         /// <inheritdoc />
//         protected override void OnDefineNode()
//         {
//             base.OnDefineNode();
//             this.DefineNodes();
//         }
//
//         protected override void Init(ref BlobBuilder builder, ref StateSwitchData execution, GraphBuildState state)
//         {
//             execution.CurrentStateKey = this.data.CurrentStateKey;
//
//             var map = builder.AllocateHashMap(ref execution.Executions, this.data.States.Count);
//
//             for (var index = 0; index < this.data.States.Count; index++)
//             {
//                 var s = this.data.States[index];
//                 ref var ex = ref map.AddUnique(s.Value);
//
//                 var localPorts = this.ports[index];
//                 Assert.AreEqual(1, localPorts.Count);
//                 NodeUtil.AllocateExecution(ref builder, ref ex, state, localPorts[0].Output);
//             }
//         }
//
//         private void DefineNodes()
//         {
//             this.AddOutputHiddenPort();
//
//             var states = this.data.GetStates();
//
//             // Remove old states
//             for (var index = this.data.States.Count - 1; index >= 0; index--)
//             {
//                 if (states.ContainsKey(this.data.States[index].Value))
//                 {
//                     continue;
//                 }
//
//                 this.data.States.RemoveAt(index);
//             }
//
//             // Update name values and add any missing states
//             foreach (var state in states)
//             {
//                 var index = this.data.States.FindIndex(s => s.Value == state.Key);
//
//                 if (index != -1)
//                 {
//                     // Update name if it was changed
//                     var s = this.data.States[index];
//                     s.Name = state.Value;
//                     this.data.States[index] = s;
//                 }
//                 else
//                 {
//                     this.data.States.Add(new StateSwitchNode<TAsset>.NameValue(state.Value, state.Key));
//                 }
//             }
//
//             this.data.States.Sort((k1, k2) => k1.Value.CompareTo(k2.Value));
//
//             for (var index = 0; index < this.data.States.Count; index++)
//             {
//                 var state = this.data.States[index];
//
//                 var localPorts = new List<(GraphPort Input, GraphPort Output)>();
//                 this.ports.Add(localPorts);
//
//                 this.CreatePortsFor(state, index);
//             }
//         }
//
//         private void CreatePortsFor(StateSwitchNode<TAsset>.NameValue state, int index)
//         {
//             var localPorts = this.ports[index];
//             localPorts.Clear();
//
//             var startIndex = 1;
//             for (var i = 0; i < index; i++)
//             {
//                 startIndex += this.ports[i].Count;
//             }
//
//             var input = this.AddInputHiddenPort(startIndex);
//             var outputPort = this.AddOutputExecutionPort(state.Name, $"{ActionPrefix}{index}", index: startIndex);
//             localPorts.Add((input, outputPort));
//         }
//     }
// }
