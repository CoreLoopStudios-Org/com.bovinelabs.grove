// // <copyright file="GraphRuntimeWindow.cs" company="BovineLabs">
// //     Copyright (c) BovineLabs. All rights reserved.
// // </copyright>
//
// namespace BovineLabs.Grove.Editor
// {
//     using System;
//     using System.Collections.Generic;
//     using System.Diagnostics.CodeAnalysis;
//     using System.Reflection;
//     using BovineLabs.Core.Editor.Internal;
//     using BovineLabs.Core.Extensions;
//     using BovineLabs.Core.Utility;
//     using BovineLabs.Grove.Core;
//     using BovineLabs.Grove.Data.Core;
//     using Unity.Burst;
//     using Unity.Collections.LowLevel.Unsafe;
//     using Unity.Entities;
//     using UnityEditor;
//     using UnityEngine.UIElements;
//
//     [SuppressMessage("ReSharper", "StaticMemberInGenericType", Justification = "Intended")]
//     public abstract unsafe class GraphRuntimeWindow<T, TR> : EditorWindow
//         where T : unmanaged, IContext<T>
//         where TR : unmanaged, IGraphReference<T>
//     {
//         private static readonly Dictionary<int, Type> TypeMap = new();
//         private static readonly HashSet<IntPtr> Processed = new();
//
//         private World? world;
//         private Entity entity;
//
//         private void AddType(Type t)
//         {
//             var type = t;
//
//             if (t.IsGenericType)
//             {
//                 if (t.GetGenericArguments().Length != 1)
//                 {
//                     return;
//                 }
//
//                 type = t.MakeGenericType(typeof(T));
//             }
//
//             TypeMap.Add(BurstRuntime.GetHashCode32(type), type);
//         }
//
//         private void OnEnable()
//         {
//             if (TypeMap.Count > 0)
//             {
//                 return;
//             }
//
//             foreach (var t in ReflectionUtility.GetAllOpenGenericImplementations(typeof(IExecution<>)))
//             {
//                 this.AddType(t);
//             }
//
//             foreach (var t in ReflectionUtility.GetAllOpenGenericImplementations(typeof(IData<>)))
//             {
//                 this.AddType(t);
//             }
//         }
//
//         private void Update()
//         {
//             if (!EntitySelection.IsSelected)
//             {
//                 if (this.world != null)
//                 {
//                     this.world = null;
//                     this.entity = default;
//
//                     this.Rebuild();
//                 }
//
//                 return;
//             }
//
//             if (this.world != EntitySelection.World || this.entity != EntitySelection.Entity)
//             {
//                 this.world = EntitySelection.World;
//                 this.entity = EntitySelection.Entity;
//
//                 // Change of selection, rebuild
//                 this.Rebuild();
//             }
//         }
//
//         private void Rebuild()
//         {
//             this.rootVisualElement.Clear();
//             Processed.Clear();
//
//             if (this.world == null || !this.world.EntityManager.Exists(this.entity) || !this.world.EntityManager.HasComponent<TR>(this.entity))
//             {
//                 return;
//             }
//
//             var em = this.world.EntityManager;
//
//             var c = ComponentType.ReadWrite<TR>();
//             if (c.IsBuffer)
//             {
//                 var buffer = em.GetUntypedBuffer(this.entity, c);
//
//                 for (var index = 0; index < buffer.Length; index++)
//                 {
//                     var b = (TR*)buffer[index];
//                     ref var execution = ref b->GraphRef.Value.Root.Value;
//                     this.Build(ref execution);
//                 }
//             }
//             else
//             {
//                 var b = (TR*)em.GetComponentDataRaw(this.entity, c);
//                 ref var execution = ref b->GraphRef.Value.Root.Value;
//                 this.Build(ref execution);
//             }
//         }
//
//         private void Build(ref Execution<T> execution)
//         {
//             if (execution.Header.TypeHash == 0)
//             {
//                 return;
//             }
//
//             var ptr = (byte*)UnsafeUtility.AddressOf(ref execution) + sizeof(ExecutionHeader);
//             var type = TypeMap[execution.Header.TypeHash];
//             this.CreateElementFromFields(type, ptr);
//         }
//
//         private void Build(ref Data<T> data)
//         {
//             if (data.Header.TypeHash == 0)
//             {
//                 return;
//             }
//
//             var ptr = (byte*)UnsafeUtility.AddressOf(ref data) + sizeof(DataHeader);
//             var type = TypeMap[data.Header.TypeHash];
//             this.CreateElementFromFields(type, ptr);
//         }
//
//         private void CreateElementFromFields(Type type, byte* ptr)
//         {
//             if (!Processed.Add((IntPtr)ptr))
//             {
//                 return;
//             }
//
//             var ve = new VisualElement();
//             ve.Add(new Label { text = type.Name });
//             this.rootVisualElement.Add(ve);
//
//             foreach (var field in type.GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public))
//             {
//                 this.ExecuteField(ptr, field, ve);
//             }
//         }
//
//         private void ExecuteField(byte* ptr, FieldInfo field, VisualElement visualElement)
//         {
//             if (field.FieldType == typeof(BlobPtr<Execution<T>>))
//             {
//                 var offset = UnsafeUtility.GetFieldOffset(field);
//                 var executionPtr = ptr + offset;
//                 ref var executionRef = ref UnsafeUtility.AsRef<BlobPtr<Execution<T>>>(executionPtr);
//
//                 if (executionRef.IsValid)
//                 {
//                     this.Build(ref executionRef.Value);
//                 }
//             }
//             else if (field.FieldType == typeof(BlobArray<BlobPtr<Execution<T>>>))
//             {
//                 var offset = UnsafeUtility.GetFieldOffset(field);
//                 var executionPtr = ptr + offset;
//                 ref var executionArray = ref UnsafeUtility.AsRef<BlobArray<BlobPtr<Execution<T>>>>(executionPtr);
//
//                 for (var i = 0; i < executionArray.Length; i++)
//                 {
//                     ref var executionRef = ref executionArray[i];
//
//                     if (executionRef.IsValid)
//                     {
//                         this.Build(ref executionRef.Value);
//                     }
//                 }
//             }
//             else if (field.FieldType == typeof(BlobPtr<Data<T>>))
//             {
//                 var offset = UnsafeUtility.GetFieldOffset(field);
//                 var dataPtr = ptr + offset;
//                 ref var dataRef = ref UnsafeUtility.AsRef<BlobPtr<Data<T>>>(dataPtr);
//
//                 if (dataRef.IsValid)
//                 {
//                     this.Build(ref dataRef.Value);
//                 }
//             }
//             else if (field.FieldType == typeof(BlobArray<BlobPtr<Data<T>>>))
//             {
//                 var offset = UnsafeUtility.GetFieldOffset(field);
//                 var dataPtr = ptr + offset;
//                 ref var dataArray = ref UnsafeUtility.AsRef<BlobArray<BlobPtr<Data<T>>>>(dataPtr);
//
//                 for (var i = 0; i < dataArray.Length; i++)
//                 {
//                     ref var dataRef = ref dataArray[i];
//
//                     if (dataRef.IsValid)
//                     {
//                         this.Build(ref dataRef.Value);
//                     }
//                 }
//             }
//             else
//             {
//                 visualElement.Add(new Label { text = $"  {field.FieldType.Name}" });
//             }
//         }
//     }
// }


